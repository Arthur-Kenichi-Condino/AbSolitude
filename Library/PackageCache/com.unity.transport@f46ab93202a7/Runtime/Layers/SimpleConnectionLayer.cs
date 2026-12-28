using System.Runtime.InteropServices;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Networking.Transport.Utilities;
using UnityEngine;

namespace Unity.Networking.Transport
{
    [BurstCompile]
    internal struct SimpleConnectionLayer : INetworkLayer
    {
        internal const byte k_ProtocolVersion = 1;
        internal const int k_HeaderSize = 1 + ConnectionToken.k_Length;
        internal const int k_HandshakeSize = 4 + k_HeaderSize;
        internal const uint k_ProtocolSignatureAndVersion = 0x00505455 | (k_ProtocolVersion << 24); // Reversed for endianness
        private const int k_DeferredSendsQueueSize = 64;

        internal enum ConnectionState
        {
            Default = 0,
            AwaitingAccept,
            PathMtuDiscovery,
            PathMtuDiscoveryStageTwo,
            Established,
            Disconnected,
        }

        internal enum HandshakeType : byte
        {
            ConnectionRequest = 1,
            ConnectionAccept = 2,
        }

        internal enum MessageType : byte
        {
            Data = 1,
            Disconnect = 2,
            Heartbeat = 3,
            MtuCheck = 4,
            MtuAck = 5,
        }

        internal struct SimpleConnectionData
        {
            public ConnectionId UnderlyingConnection;
            public ConnectionToken Token;
            public ConnectionState State;
            public long LastReceiveTime;
            public long LastSendTime;
            public long LastMtuSendTime;
            public int ConnectionAttempts;

            private byte m_IsLocal;
            public bool IsLocal
            {
                get => m_IsLocal != 0;
                set => m_IsLocal = (byte)(value ? 1 : 0);
            }

            private byte m_ReceivedMtuAck;
            public bool ReceivedMtuAck
            {
                get => m_ReceivedMtuAck != 0;
                set => m_ReceivedMtuAck = (byte)(value ? 1 : 0);
            }
        }

        internal struct SimpleConnectionLayerContext
        {
            public ConnectionList Connections;

            // Will not be initialized if layer below doesn't have a connection list.
            [NativeDisableContainerSafetyRestriction]
            public ConnectionList UnderlyingConnections;

            public ConnectionDataMap<SimpleConnectionData> ConnectionsData;
            public NativeHashMap<ConnectionToken, ConnectionId> TokensHashMap;
            public NativeHashMap<ConnectionId, ConnectionPayload> ConnectionPayloads;
            public PacketsQueue DeferredSends;
            public int DownStreamPacketPadding;
        }

        public void Initialize(ref ConnectionList connections, ref NetworkLayerContext ctx, ref int padding, out NetworkLayerOperations operations)
        {
            operations = new NetworkLayerOperations
            {
                Dispose = BurstCompiler.CompileFunctionPointer<NetworkLayerOperations.DisposeDelegate>(Dispose),
                Receive = BurstCompiler.CompileFunctionPointer<NetworkLayerOperations.ReceiveDelegate>(Receive),
                Send = BurstCompiler.CompileFunctionPointer<NetworkLayerOperations.SendDelegate>(Send),
            };

            var networkConfigParameters = ctx.Settings.GetNetworkConfigParameters();

            ctx.SimpleConnection.DownStreamPacketPadding = padding;
            padding += k_HeaderSize;

            if (connections.IsCreated)
                ctx.SimpleConnection.UnderlyingConnections = connections;

            connections = ctx.SimpleConnection.Connections = ConnectionList.Create();
            ctx.SimpleConnection.ConnectionsData = new ConnectionDataMap<SimpleConnectionData>(1, default(SimpleConnectionData), Allocator.Persistent);
            ctx.SimpleConnection.TokensHashMap = new NativeHashMap<ConnectionToken, ConnectionId>(1, Allocator.Persistent);
            ctx.SimpleConnection.ConnectionPayloads = new NativeHashMap<ConnectionId, ConnectionPayload>(1, Allocator.Persistent);
            ctx.SimpleConnection.DeferredSends = new PacketsQueue(k_DeferredSendsQueueSize, networkConfigParameters.maxMessageSize);
        }

        [BurstCompile(DisableDirectCall = true)]
        [AOT.MonoPInvokeCallback(typeof(NetworkLayerOperations.DisposeDelegate))]
        private static void Dispose(ref NetworkLayerContext ctx)
        {
            ctx.SimpleConnection.Connections.Dispose();
            ctx.SimpleConnection.ConnectionsData.Dispose();
            ctx.SimpleConnection.TokensHashMap.Dispose();
            ctx.SimpleConnection.ConnectionPayloads.Dispose();
            ctx.SimpleConnection.DeferredSends.Dispose();
        }

        [BurstCompile(DisableDirectCall = true)]
        [AOT.MonoPInvokeCallback(typeof(NetworkLayerOperations.ReceiveDelegate))]
        private static void Receive(ref NetworkLayerContext ctx, ref PacketsQueue queue)
        {
            ProcessReceivedMessages(ref ctx, ref queue);
            ProcessConnectionStates(ref ctx);
        }

        [BurstCompile(DisableDirectCall = true)]
        [AOT.MonoPInvokeCallback(typeof(NetworkLayerOperations.SendDelegate))]
        private static void Send(ref NetworkLayerContext ctx, ref PacketsQueue queue)
        {
            // Process all data messages
            var count = queue.Count;
            for (int i = 0; i < count; i++)
            {
                var packetProcessor = queue[i];
                if (packetProcessor.Length == 0)
                    continue;

                var connection = packetProcessor.ConnectionRef;
                var connectionData = ctx.SimpleConnection.ConnectionsData[connection];
                var connectionToken = connectionData.Token;

                packetProcessor.PrependToPayload(connectionToken);
                packetProcessor.PrependToPayload((byte)MessageType.Data);

                packetProcessor.ConnectionRef = connectionData.UnderlyingConnection;

                connectionData.LastSendTime = ctx.Time;
                ctx.SimpleConnection.ConnectionsData[connection] = connectionData;
            }

            // Send all control messages
            var deferredCount = ctx.SimpleConnection.DeferredSends.Count;
            for (int i = 0; i < deferredCount; i++)
            {
                if (queue.EnqueuePacket(out var packetProcessor))
                {
                    var deferredPacketProcessor = ctx.SimpleConnection.DeferredSends[i];
                    var connection = deferredPacketProcessor.ConnectionRef;
                    var connectionData = ctx.SimpleConnection.ConnectionsData[connection];

                    packetProcessor.ConnectionRef = connectionData.UnderlyingConnection;
                    packetProcessor.EndpointRef = ctx.SimpleConnection.Connections.GetConnectionEndpoint(connection);

                    // Remove the header from the offset, since our deferred packet already
                    // includes it. Without this we can't defer MTU-sized packets.
                    packetProcessor.SetUnsafeMetadata(0, packetProcessor.Offset - k_HeaderSize);

                    packetProcessor.AppendToPayload(deferredPacketProcessor);

                    connectionData.LastSendTime = ctx.Time;
                    ctx.SimpleConnection.ConnectionsData[connection] = connectionData;
                }
            }
            ctx.SimpleConnection.DeferredSends.Clear();
        }

        private static void ProcessConnectionStates(ref NetworkLayerContext ctx)
        {
            // Disconnect if underlying connection is disconnecting.
            if (ctx.SimpleConnection.UnderlyingConnections.IsCreated)
            {
                var newlyDisconnecting = ctx.SimpleConnection.UnderlyingConnections.GetNewDisconnections(Allocator.Temp);
                var disconnectingCount = newlyDisconnecting.Length;
                for (int i = 0; i < disconnectingCount; i++)
                {
                    var newDisconnection = newlyDisconnecting[i];

                    var connectionId = FindConnectionByUnderlyingConnection(ref ctx, ref newDisconnection.Connection);
                    if (!connectionId.IsCreated)
                        continue;

                    var connectionState = ctx.SimpleConnection.Connections.GetConnectionState(connectionId);
                    if (connectionState == NetworkConnection.State.Disconnected ||
                        connectionState == NetworkConnection.State.Disconnecting)
                    {
                        continue;
                    }

                    var connectionData = ctx.SimpleConnection.ConnectionsData[connectionId];

                    ctx.SimpleConnection.Connections.StartDisconnecting(ref connectionId, newDisconnection.Reason);
                    connectionData.State = ConnectionState.Default;
                    ctx.SimpleConnection.ConnectionsData[connectionId] = connectionData;
                }
            }

            var count = ctx.SimpleConnection.Connections.Count;
            for (int i = 0; i < count; i++)
            {
                var connectionId = ctx.SimpleConnection.Connections.ConnectionAt(i);
                var connectionState = ctx.SimpleConnection.Connections.GetConnectionState(connectionId);

                switch (connectionState)
                {
                    case NetworkConnection.State.Disconnecting:
                        ProcessDisconnecting(ref ctx, ref connectionId);
                        break;
                    case NetworkConnection.State.Connecting:
                        ProcessConnecting(ref ctx, ref connectionId);
                        break;
                    case NetworkConnection.State.Connected:
                        ProcessConnected(ref ctx, ref connectionId);
                        break;
                }
            }
        }

        private static void ProcessDisconnecting(ref NetworkLayerContext ctx, ref ConnectionId connectionId)
        {
            var connectionData = ctx.SimpleConnection.ConnectionsData[connectionId];

            // If we're disconnecting on an established connection, send a disconnect.
            if (connectionData.State == ConnectionState.Established || connectionData.State == ConnectionState.PathMtuDiscovery || connectionData.State == ConnectionState.PathMtuDiscoveryStageTwo)
            {
                connectionData.State = ConnectionState.Disconnected;
                EnqueueDeferredMessage(ref ctx, connectionId, MessageType.Disconnect, ref connectionData.Token);
            }
            else
            {
                connectionData.State = ConnectionState.Disconnected;
                ConnectionListUtility.Disconnect(ref ctx.SimpleConnection.UnderlyingConnections, ref connectionData.UnderlyingConnection);
                ctx.SimpleConnection.Connections.FinishDisconnecting(ref connectionId);
                ctx.SimpleConnection.TokensHashMap.Remove(connectionData.Token);
            }
            ctx.SimpleConnection.ConnectionsData[connectionId] = connectionData;
        }

        private static void ProcessConnecting(ref NetworkLayerContext ctx, ref ConnectionId connectionId)
        {
            var connectionData = ctx.SimpleConnection.ConnectionsData[connectionId];
            var connectionState = connectionData.State;

            if (connectionState == ConnectionState.PathMtuDiscovery)
            {
                if (ctx.Time - connectionData.LastMtuSendTime > 300)
                {
                    SendMtuDiscoveryMessages(ref ctx, connectionId, ref connectionData);
                    connectionData.State = ConnectionState.PathMtuDiscoveryStageTwo;
                    ctx.SimpleConnection.ConnectionsData[connectionId] = connectionData;
                }
                ProcessConnected(ref ctx, ref connectionId);
            }
            else if (connectionState == ConnectionState.PathMtuDiscoveryStageTwo)
            {
                if (ctx.Time - connectionData.LastMtuSendTime > 300)
                {
                    // For backward compatibility: If we receive NO acks at all, use the configured max size.
                    if (!connectionData.ReceivedMtuAck)
                    {
                        var maxMessageSize = ctx.Settings.GetNetworkConfigParameters().maxMessageSize;
                        ctx.SimpleConnection.Connections.SetConnectionPathMtu(connectionId, maxMessageSize);
                    }

                    connectionData.State = ConnectionState.Established;
                    if (connectionData.IsLocal)
                    {
                        ctx.SimpleConnection.Connections.FinishConnectingFromLocal(ref connectionId);
                    }
                    else
                    {
                        ctx.SimpleConnection.Connections.FinishConnectingFromRemote(ref connectionId);
                    }

                    connectionData.LastReceiveTime = ctx.Time;

                    ctx.SimpleConnection.ConnectionsData[connectionId] = connectionData;
                    ProcessConnected(ref ctx, ref connectionId);
                }
            }
            else if (connectionState == ConnectionState.Default)
            {
                var endpoint = ctx.SimpleConnection.Connections.GetConnectionEndpoint(connectionId);
                if (endpoint == default)
                        return; // Must be in the process of looking up the hostname.

                if (ConnectionListUtility.TryConnect(ref ctx.SimpleConnection.UnderlyingConnections, ref endpoint, ref connectionData.UnderlyingConnection))
                {
                    // The connection was just created, we need to initialize it.
                    connectionData.State = ConnectionState.AwaitingAccept;
                    connectionData.Token = RandomHelpers.GetRandomConnectionToken();
                    connectionData.LastSendTime = ctx.Time;
                    connectionData.ConnectionAttempts++;

                    ctx.SimpleConnection.TokensHashMap.Add(connectionData.Token, connectionId);

                    EnqueueDeferredMessage(ref ctx, connectionId, HandshakeType.ConnectionRequest, ref connectionData.Token);

                    ctx.SimpleConnection.ConnectionsData[connectionId] = connectionData;
                    return;
                }

                ctx.SimpleConnection.ConnectionsData[connectionId] = connectionData;
            }

            // Check for connect timeout and connection attempts.
            // Note that while connecting, LastSendTime can only track connection requests.
            var networkConfig = ctx.Settings.GetNetworkConfigParameters();
            if (ctx.Time - connectionData.LastSendTime > networkConfig.connectTimeoutMS)
            {
                if (connectionData.ConnectionAttempts >= networkConfig.maxConnectAttempts)
                {
                    ctx.SimpleConnection.Connections.StartDisconnecting(ref connectionId, Error.DisconnectReason.MaxConnectionAttempts);
                    ProcessDisconnecting(ref ctx, ref connectionId);
                }
                else
                {
                    connectionData.ConnectionAttempts++;
                    connectionData.LastSendTime = ctx.Time;

                    ctx.SimpleConnection.ConnectionsData[connectionId] = connectionData;

                    // Send connect request only if underlying connection has been fully established.
                    if (connectionState == ConnectionState.AwaitingAccept)
                        EnqueueDeferredMessage(ref ctx, connectionId, HandshakeType.ConnectionRequest, ref connectionData.Token);
                }
            }
        }

        private static void ProcessConnected(ref NetworkLayerContext ctx, ref ConnectionId connectionId)
        {
            var connectionData = ctx.SimpleConnection.ConnectionsData[connectionId];
            var networkConfig = ctx.Settings.GetNetworkConfigParameters();

            // Check for the disconnect timeout.
            if (networkConfig.disconnectTimeoutMS > 0 && ctx.Time - connectionData.LastReceiveTime > networkConfig.disconnectTimeoutMS)
            {
                ctx.SimpleConnection.Connections.StartDisconnecting(ref connectionId, Error.DisconnectReason.Timeout);
                ProcessDisconnecting(ref ctx, ref connectionId);
            }

            // Check for the heartbeat timeout.
            if (networkConfig.heartbeatTimeoutMS > 0 && ctx.Time - connectionData.LastSendTime > networkConfig.heartbeatTimeoutMS)
            {
                EnqueueDeferredMessage(ref ctx, connectionId, MessageType.Heartbeat, ref connectionData.Token);
            }
        }

        private static unsafe void SendMtuDiscoveryMessages(ref NetworkLayerContext ctx, ConnectionId connectionId, ref SimpleConnectionData connectionData)
        {
            connectionData.LastSendTime = ctx.Time;
            connectionData.LastMtuSendTime = ctx.Time;
            var payload = new ConnectionPayload();
            UnsafeUtility.MemClear(payload.Data, NetworkParameterConstants.AbsoluteMaxMessageSize);

            var overheadSize = ctx.SimpleConnection.DownStreamPacketPadding + sizeof(ushort) + k_HeaderSize;
            var minimumSize = NetworkParameterConstants.AbsoluteMinimumMtuSize;
            var maxMessageSize = ctx.Settings.GetNetworkConfigParameters().maxMessageSize;

            // Check the minimum size.
            payload.Length = minimumSize - overheadSize;
            EnqueueDeferredMessage(ref ctx, connectionId, MessageType.MtuCheck, ref connectionData.Token, payload);

            // Check the maximum size minus 100 bytes (if larger than minimum).
            if (maxMessageSize - 100 > minimumSize)
            {
                payload.Length = maxMessageSize - 100 - overheadSize;
                EnqueueDeferredMessage(ref ctx, connectionId, MessageType.MtuCheck, ref connectionData.Token, payload);
            }

            // Check the maximum size minus 20 bytes (if larger than minimum).
            if (maxMessageSize - 20 > minimumSize)
            {
                payload.Length = maxMessageSize - 20 - overheadSize;
                EnqueueDeferredMessage(ref ctx, connectionId, MessageType.MtuCheck, ref connectionData.Token, payload);
            }

            // Check the maximum size.
            payload.Length = maxMessageSize - overheadSize;
            EnqueueDeferredMessage(ref ctx, connectionId, MessageType.MtuCheck, ref connectionData.Token, payload);
        }

        private static unsafe void SendMtuAck(ref NetworkLayerContext ctx, ConnectionId connectionId, ushort size)
        {
            size += k_HeaderSize;
            size += (ushort)ctx.SimpleConnection.DownStreamPacketPadding;
            size += sizeof(ushort);

            var connectionData = ctx.SimpleConnection.ConnectionsData[connectionId];
            connectionData.LastSendTime = ctx.Time;
            var payload = new ConnectionPayload();
            UnsafeUtility.MemClear(payload.Data, NetworkParameterConstants.AbsoluteMaxMessageSize);
            payload.Length = UnsafeUtility.SizeOf<ushort>();
            UnsafeUtility.MemCpy(payload.Data, &size, UnsafeUtility.SizeOf<ushort>());
            EnqueueDeferredMessage(ref ctx, connectionId, MessageType.MtuAck, ref connectionData.Token, payload);
        }

        private static void ProcessReceivedMessages(ref NetworkLayerContext ctx, ref PacketsQueue queue)
        {
            var count = queue.Count;
            for (int i = 0; i < count; i++)
            {
                var packetProcessor = queue[i];

                if (packetProcessor.Length == 0)
                    continue;

                if (ProcessHandshakeReceive(ref ctx, ref packetProcessor))
                {
                    packetProcessor.Drop();
                    continue;
                }

                if (packetProcessor.Length < k_HeaderSize)
                {
                    packetProcessor.Drop();
                    continue;
                }

                var messageType = (MessageType)packetProcessor.RemoveFromPayloadStart<byte>();
                var connectionToken = packetProcessor.RemoveFromPayloadStart<ConnectionToken>();
                var connectionId = FindConnectionByToken(ref ctx, ref connectionToken);

                if (!connectionId.IsCreated)
                {
                    packetProcessor.Drop();
                    continue;
                }

                var connectionState = ctx.SimpleConnection.Connections.GetConnectionState(connectionId);
                var connectionData = ctx.SimpleConnection.ConnectionsData[connectionId];

                if (connectionData.State == ConnectionState.Disconnected)
                {
                    packetProcessor.Drop();
                    continue;
                }

                // If we were still waiting on an accept message and receive any message for the
                // connection, consider the connection accepted. This way we won't drop messages
                // sent by the server if the accept is lost.
                if (connectionState == NetworkConnection.State.Connecting &&
                    connectionData.State == ConnectionState.AwaitingAccept)
                {
                    ctx.SimpleConnection.ConnectionPayloads.Remove(connectionId);

                    var networkConfig = ctx.Settings.GetNetworkConfigParameters();
                    var maxMessageSize = networkConfig.maxMessageSize;
                    var performMtuDiscovery = networkConfig.performPathMtuDiscovery;
                    if (maxMessageSize <= NetworkParameterConstants.AbsoluteMinimumMtuSize || !performMtuDiscovery)
                    {
                        ctx.SimpleConnection.Connections.SetConnectionPathMtu(connectionId, maxMessageSize);
                        connectionData.State = ConnectionState.Established;
                        if (connectionData.IsLocal)
                        {
                            ctx.SimpleConnection.Connections.FinishConnectingFromLocal(ref connectionId);
                        }
                        else
                        {
                            ctx.SimpleConnection.Connections.FinishConnectingFromRemote(ref connectionId);
                        }
                        ctx.SimpleConnection.ConnectionsData[connectionId] = connectionData;
                    }
                    else
                    {
                        connectionData.State = ConnectionState.PathMtuDiscovery;
                        SendMtuDiscoveryMessages(ref ctx, connectionId, ref connectionData);
                    }
                }
                else if (connectionState != NetworkConnection.State.Connected)
                {
                    if (connectionData.State != ConnectionState.PathMtuDiscovery &&
                        connectionData.State != ConnectionState.PathMtuDiscoveryStageTwo)
                    {
                        packetProcessor.Drop();
                        continue;
                    }
                }

                switch (messageType)
                {
                    case MessageType.MtuCheck:
                    {
                        if (connectionState == NetworkConnection.State.Disconnecting ||
                            connectionState == NetworkConnection.State.Disconnected)
                        {
                            packetProcessor.Drop();
                            continue;
                        }
                        PreprocessMessage(ref ctx, ref connectionId, ref packetProcessor.EndpointRef);
                        var size = packetProcessor.RemoveFromPayloadStart<ushort>();
                        SendMtuAck(ref ctx, connectionId, size);
                        packetProcessor.Drop();
                        break;
                    }
                    case MessageType.MtuAck:
                    {
                        if (connectionState == NetworkConnection.State.Disconnecting ||
                            connectionState == NetworkConnection.State.Disconnected)
                        {
                            packetProcessor.Drop();
                            continue;
                        }
                        PreprocessMessage(ref ctx, ref connectionId, ref packetProcessor.EndpointRef);
                        // Have to refetch connection data to avoid overwriting the LastReceivedTime set by PreprocessMessage()
                        connectionData = ctx.SimpleConnection.ConnectionsData[connectionId];
                        connectionData.ReceivedMtuAck = true;
                        ctx.SimpleConnection.ConnectionsData[connectionId] = connectionData;
                        if (connectionData.State == ConnectionState.PathMtuDiscovery ||
                            connectionData.State == ConnectionState.PathMtuDiscoveryStageTwo)
                        {
                            packetProcessor.RemoveFromPayloadStart<ushort>(); // Scrap the payload size.
                            var size = packetProcessor.RemoveFromPayloadStart<ushort>(); // Read the MTU value.
                            var currentSize = ctx.SimpleConnection.Connections.GetConnectionPathMtu(connectionId);
                            if (size > currentSize)
                            {
                                ctx.SimpleConnection.Connections.SetConnectionPathMtu(connectionId, size);
                            }

                            var maxMessageSize = ctx.Settings.GetNetworkConfigParameters().maxMessageSize;
                            if (size == maxMessageSize)
                            {
                                connectionData.State = ConnectionState.Established;
                                if (connectionData.IsLocal)
                                {
                                    ctx.SimpleConnection.Connections.FinishConnectingFromLocal(ref connectionId);
                                }
                                else
                                {
                                    ctx.SimpleConnection.Connections.FinishConnectingFromRemote(ref connectionId);
                                }
                                ctx.SimpleConnection.ConnectionsData[connectionId] = connectionData;
                            }
                        }

                        packetProcessor.Drop();
                        break;
                    }
                    case MessageType.Disconnect:
                    {
                        ctx.SimpleConnection.Connections.StartDisconnecting(ref connectionId, Error.DisconnectReason.ClosedByRemote);
                        connectionData.State = ConnectionState.Disconnected;
                        ctx.SimpleConnection.ConnectionsData[connectionId] = connectionData;

                        ProcessDisconnecting(ref ctx, ref connectionId);

                        packetProcessor.Drop();
                        break;
                    }
                    case MessageType.Data:
                    {
                        PreprocessMessage(ref ctx, ref connectionId, ref packetProcessor.EndpointRef);
                        packetProcessor.ConnectionRef = connectionId;
                        break;
                    }
                    case MessageType.Heartbeat:
                    {
                        PreprocessMessage(ref ctx, ref connectionId, ref packetProcessor.EndpointRef);
                        packetProcessor.Drop();
                        break;
                    }
                    default:
                        Debug.LogWarning($"Received message with type {(byte)messageType} was not processed.");
                        packetProcessor.Drop();
                        break;
                }
            }
        }

        private static void PreprocessMessage(ref NetworkLayerContext ctx, ref ConnectionId connectionId, ref NetworkEndpoint endpoint)
        {
            var connectionData = ctx.SimpleConnection.ConnectionsData[connectionId];

            // Update the endpoint for reconnection, but only if the connection was previously
            // fully establilshed.
            if (connectionData.State == ConnectionState.Established)
                ctx.SimpleConnection.Connections.UpdateConnectionAddress(ref connectionId, ref endpoint);

            // Any valid message updates last receive time
            connectionData.LastReceiveTime = ctx.Time;

            ctx.SimpleConnection.ConnectionsData[connectionId] = connectionData;
        }

        private static ConnectionId FindConnectionByToken(ref NetworkLayerContext ctx, ref ConnectionToken token)
        {
            if (ctx.SimpleConnection.TokensHashMap.TryGetValue(token, out var connectionId))
                return connectionId;

            return default;
        }

        private static ConnectionId FindConnectionByUnderlyingConnection(ref NetworkLayerContext ctx, ref ConnectionId underlyingConnection)
        {
            var count = ctx.SimpleConnection.ConnectionsData.Length;
            for (int i = 0; i < count; i++)
            {
                var connectionData = ctx.SimpleConnection.ConnectionsData.DataAt(i);
                if (connectionData.UnderlyingConnection == underlyingConnection)
                    return ctx.SimpleConnection.ConnectionsData.ConnectionAt(i);
            }

            return default;
        }

        private static unsafe bool ProcessHandshakeReceive(ref NetworkLayerContext ctx, ref PacketProcessor packetProcessor)
        {
            if (packetProcessor.Length < SimpleConnectionLayer.k_HandshakeSize)
                return false;

            if ((packetProcessor.GetPayloadDataRef<uint>(0) & 0x00FFFFFF) == (k_ProtocolSignatureAndVersion & 0x00FFFFFF))
            {
                var signatureAndVersion = packetProcessor.RemoveFromPayloadStart<uint>();
                var protocolVersion = (byte)(signatureAndVersion >> 24);
                if (protocolVersion != k_ProtocolVersion)
                {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                    Debug.LogWarning($"Simple Connection Protocol version mismatch. This could happen if remote connection UTP version is different. (local: {k_ProtocolVersion}, remote: {protocolVersion})");
#endif
                    return true;
                }

                var handshakeSeq = (HandshakeType)packetProcessor.RemoveFromPayloadStart<byte>();
                var connectionToken = packetProcessor.RemoveFromPayloadStart<ConnectionToken>();
                var connectionId = FindConnectionByToken(ref ctx, ref connectionToken);
                var connectionData = ctx.SimpleConnection.ConnectionsData[connectionId];
                switch (handshakeSeq)
                {
                    case HandshakeType.ConnectionRequest:
                    {
                        var send = false;
                        // Whole new connection request for a new connection.
                        if (!connectionId.IsCreated)
                        {
                            connectionId = ctx.SimpleConnection.Connections.StartConnecting(ref packetProcessor.EndpointRef);
                            connectionData = new SimpleConnectionData
                            {
                                State = ConnectionState.PathMtuDiscovery,
                                Token = connectionToken,
                                UnderlyingConnection = packetProcessor.ConnectionRef,
                                IsLocal = false
                            };
                            ctx.SimpleConnection.TokensHashMap.Add(connectionToken, connectionId);
                            send = true;
                        }

                        // Get the connect payload, if any.
                        if (packetProcessor.Length > sizeof(ushort))
                        {
                            var length = packetProcessor.RemoveFromPayloadStart<ushort>();

                            // Ignore connect payload if length is off.
                            if (length == packetProcessor.Length)
                            {
                                var connectPayload = new ConnectionPayload { Length = length };
                                packetProcessor.CopyPayload(connectPayload.Data, length);

                                ctx.SimpleConnection.ConnectionPayloads[connectionId] = connectPayload;
                            }
                        }

                        connectionData.LastSendTime = ctx.Time;
                        ctx.SimpleConnection.ConnectionsData[connectionId] = connectionData;

                        EnqueueDeferredMessage(ref ctx, connectionId, HandshakeType.ConnectionAccept, ref connectionToken);
                        if (send)
                        {
                            var networkConfig = ctx.Settings.GetNetworkConfigParameters();
                            var maxMessageSize = networkConfig.maxMessageSize;
                            var performMtuDiscovery = networkConfig.performPathMtuDiscovery;
                            if (maxMessageSize <= NetworkParameterConstants.AbsoluteMinimumMtuSize || !performMtuDiscovery)
                            {
                                ctx.SimpleConnection.Connections.SetConnectionPathMtu(connectionId, maxMessageSize);
                                connectionData.State = ConnectionState.Established;
                                ctx.SimpleConnection.Connections.FinishConnectingFromRemote(ref connectionId);
                                ctx.SimpleConnection.ConnectionsData[connectionId] = connectionData;
                            }
                            else
                            {
                                SendMtuDiscoveryMessages(ref ctx, connectionId, ref connectionData);
                            }
                            ctx.SimpleConnection.ConnectionsData[connectionId] = connectionData;
                        }
                        break;
                    }

                    case HandshakeType.ConnectionAccept:
                    {
                        if (connectionId.IsCreated && connectionData.State == ConnectionState.AwaitingAccept)
                        {
                            connectionData.State = ConnectionState.PathMtuDiscovery;
                            connectionData.IsLocal = true;
                            ctx.SimpleConnection.ConnectionsData[connectionId] = connectionData;
                            ctx.SimpleConnection.ConnectionPayloads.Remove(connectionId);

                            var networkConfig = ctx.Settings.GetNetworkConfigParameters();
                            var maxMessageSize = networkConfig.maxMessageSize;
                            var performMtuDiscovery = networkConfig.performPathMtuDiscovery;
                            if (maxMessageSize <= NetworkParameterConstants.AbsoluteMinimumMtuSize || !performMtuDiscovery)
                            {
                                ctx.SimpleConnection.Connections.SetConnectionPathMtu(connectionId, maxMessageSize);
                                connectionData.State = ConnectionState.Established;
                                ctx.SimpleConnection.Connections.FinishConnectingFromLocal(ref connectionId);
                            }
                            else
                            {
                                SendMtuDiscoveryMessages(ref ctx, connectionId, ref connectionData);
                            }
                            ctx.SimpleConnection.ConnectionsData[connectionId] = connectionData;

                            // Get the accept payload, if any.
                            if (packetProcessor.Length > sizeof(ushort))
                            {
                                var length = packetProcessor.RemoveFromPayloadStart<ushort>();
                                if (length == packetProcessor.Length)
                                {
                                    var acceptPayload = new ConnectionPayload { Length = length };
                                    packetProcessor.CopyPayload(acceptPayload.Data, length);

                                    ctx.SimpleConnection.ConnectionPayloads[connectionId] = acceptPayload;
                                }
                            }

                        }
                        else
                        {
                            // Received a connection accept for an unknown connection
                            return true;
                        }

                        break;
                    }

                    // We got a malformed packet
                    default:
                        return true;
                }

                connectionData = ctx.SimpleConnection.ConnectionsData[connectionId];
                connectionData.LastReceiveTime = ctx.Time;
                ctx.SimpleConnection.ConnectionsData[connectionId] = connectionData;
                return true;
            }

            return false;
        }

        private static unsafe void EnqueueDeferredMessage(ref NetworkLayerContext ctx, ConnectionId connection, HandshakeType type, ref ConnectionToken token)
        {
            if (ctx.SimpleConnection.DeferredSends.EnqueuePacket(out var packetProcessor))
            {
                packetProcessor.ConnectionRef = connection;
                packetProcessor.AppendToPayload(k_ProtocolSignatureAndVersion);
                packetProcessor.AppendToPayload(type);
                packetProcessor.AppendToPayload(token);

                var c = type == HandshakeType.ConnectionRequest ? connection : ConnectionId.Invalid;
                if (ctx.SimpleConnection.ConnectionPayloads.TryGetValue(c, out var payload) && payload.Length > 0)
                {
                    packetProcessor.AppendToPayload((ushort)payload.Length);
                    packetProcessor.AppendToPayload(payload.Data, payload.Length);
                }
            }
        }

        private static void EnqueueDeferredMessage(ref NetworkLayerContext ctx, ConnectionId connection, MessageType type, ref ConnectionToken token)
        {
            if (ctx.SimpleConnection.DeferredSends.EnqueuePacket(out var packetProcessor))
            {
                packetProcessor.ConnectionRef = connection;
                packetProcessor.AppendToPayload(type);
                packetProcessor.AppendToPayload(token);
            }
        }

        private static unsafe void EnqueueDeferredMessage(ref NetworkLayerContext ctx, ConnectionId connection, MessageType type, ref ConnectionToken token, ConnectionPayload payload)
        {
            if (ctx.SimpleConnection.DeferredSends.EnqueuePacket(out var packetProcessor))
            {
                packetProcessor.ConnectionRef = connection;
                packetProcessor.AppendToPayload(type);
                packetProcessor.AppendToPayload(token);
                packetProcessor.AppendToPayload((ushort)payload.Length);
                packetProcessor.AppendToPayload(payload.Data, payload.Length);
            }
        }

    }

#pragma warning disable CS0282
    internal partial struct NetworkLayerContext
    {
        internal SimpleConnectionLayer.SimpleConnectionLayerContext SimpleConnection;
    }
#pragma warning restore CS0282
}
