using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Networking.Transport.Relay;
using Unity.Networking.Transport.Utilities;
using UnityEngine;

namespace Unity.Networking.Transport
{
    [BurstCompile]
    internal struct RelayLayer : INetworkLayer
    {
        private const int k_DeferredSendQueueSize = 10;

        internal struct ProtocolData
        {
            public RelayConnectionStatus ConnectionStatus;
            public RelayServerData ServerData;
            public ConnectionId UnderlyingConnection;
            public long LastSentTime;
            public long LastReceiveTime;
            public long ConnectStartTime;
            public int ConnectAttemptTimeout;
            public int MaxConnectTime;
            public int HeartbeatTime;
        }

        internal struct ConnectionData
        {
            public long LastConnectAttempt;
        }

        internal struct RelayLayerContext
        {
            /// <summary>
            /// Connections at this layer level are connections to Relay Allocation Ids.
            /// That is, other clients connected through the Relay server. Therefore, the
            /// endpoints of all these connections are actually Allocation Ids.
            /// </summary>
            public ConnectionList Connections;

            /// <summary>
            /// Underlying connections contains only one connection: the one between this
            /// driver and the Relay server, using regular endpoints.
            /// </summary>
            public ConnectionList UnderlyingConnections;

            public PacketsQueue DeferredSendQueue;
            public NativeReference<ProtocolData> ProtocolData;
            public ConnectionDataMap<ConnectionData> ConnectionsData;
            public NativeParallelHashMap<NetworkEndpoint, ConnectionId> EndpointsHashMap;
        }

        public void Initialize(ref ConnectionList connections, ref NetworkLayerContext ctx, ref int padding, out NetworkLayerOperations operations)
        {
            operations = new NetworkLayerOperations
            {
                Dispose = BurstCompiler.CompileFunctionPointer<NetworkLayerOperations.DisposeDelegate>(Dispose),
                Receive = BurstCompiler.CompileFunctionPointer<NetworkLayerOperations.ReceiveDelegate>(Receive),
                Send = BurstCompiler.CompileFunctionPointer<NetworkLayerOperations.SendDelegate>(Send),
            };

            var netConfig = ctx.Settings.GetNetworkConfigParameters();

            var protocolData = new ProtocolData
            {
                ConnectionStatus = RelayConnectionStatus.NotEstablished,
                ConnectAttemptTimeout = netConfig.connectTimeoutMS,
                MaxConnectTime = netConfig.maxConnectAttempts * netConfig.connectTimeoutMS,
                HeartbeatTime = ctx.Settings.GetRelayParameters().RelayConnectionTimeMS,
                ServerData = ctx.Settings.GetRelayParameters().ServerData,
            };

            ctx.Relay.ProtocolData = new NativeReference<ProtocolData>(protocolData, Allocator.Persistent);
            ctx.Relay.DeferredSendQueue = new PacketsQueue(k_DeferredSendQueueSize, netConfig.maxMessageSize);
            ctx.Relay.ConnectionsData = new ConnectionDataMap<ConnectionData>(1, default, Allocator.Persistent);
            ctx.Relay.EndpointsHashMap = new NativeParallelHashMap<NetworkEndpoint, ConnectionId>(1, Allocator.Persistent);

            ctx.Relay.DeferredSendQueue.DefaultDataOffset = padding;

            if (connections.IsCreated)
                ctx.Relay.UnderlyingConnections = connections;

            connections = ctx.Relay.Connections = ConnectionList.Create();

            padding += RelayMessageRelay.k_Length;
        }

        [BurstCompile(DisableDirectCall = true)]
        [AOT.MonoPInvokeCallback(typeof(NetworkLayerOperations.DisposeDelegate))]
        private static void Dispose(ref NetworkLayerContext ctx)
        {
            ctx.Relay.Connections.Dispose();
            ctx.Relay.ProtocolData.Dispose();
            ctx.Relay.ConnectionsData.Dispose();
            ctx.Relay.EndpointsHashMap.Dispose();
            ctx.Relay.DeferredSendQueue.Dispose();
        }

        [BurstCompile(DisableDirectCall = true)]
        [AOT.MonoPInvokeCallback(typeof(NetworkLayerOperations.ReceiveDelegate))]
        private static void Receive(ref NetworkLayerContext ctx, ref PacketsQueue queue)
        {
            ProcessReceivedMessages(ref ctx, ref queue);
            ProcessRelayServerConnection(ref ctx);
            ProcessConnectionStates(ref ctx);
        }

        [BurstCompile(DisableDirectCall = true)]
        [AOT.MonoPInvokeCallback(typeof(NetworkLayerOperations.SendDelegate))]
        private static void Send(ref NetworkLayerContext ctx, ref PacketsQueue queue)
        {
            // Process all data messages.
            var fromAllocationId = ctx.Relay.ProtocolData.Value.ServerData.AllocationId;
            var underlyingConnectionId = ctx.Relay.ProtocolData.Value.UnderlyingConnection;
            var underlyingEndpoint = ctx.Relay.ProtocolData.Value.ServerData.Endpoint;
            var count = queue.Count;
            var actualSend = ctx.Relay.DeferredSendQueue.Count > 0;

            for (int i = 0; i < count; i++)
            {
                var packetProcessor = queue[i];

                if (packetProcessor.Length == 0)
                    continue;

                var connection = packetProcessor.ConnectionRef;
                var endpoint = ctx.Relay.Connections.GetConnectionEndpoint(connection);

                RelayMessageRelay.Write(ref packetProcessor, ref fromAllocationId, ref endpoint.AsRelayAllocationId(), (ushort)packetProcessor.Length);
                packetProcessor.ConnectionRef = underlyingConnectionId;
                packetProcessor.EndpointRef = underlyingEndpoint;

                actualSend = true;
            }

            // Send all deferred packets.
            queue.EnqueuePackets(ref ctx.Relay.DeferredSendQueue);
            ctx.Relay.DeferredSendQueue.Clear();

            if (actualSend)
            {
                var protocolData = ctx.Relay.ProtocolData.Value;
                protocolData.LastSentTime = ctx.Time;
                ctx.Relay.ProtocolData.Value = protocolData;
            }
        }

        private static void ProcessReceivedMessages(ref NetworkLayerContext ctx, ref PacketsQueue queue)
        {
            var protocolData = ctx.Relay.ProtocolData.Value;
            var count = queue.Count;

            for (int i = 0; i < count; i++)
            {
                var packetProcessor = queue[i];

                if (packetProcessor.Length < RelayMessageHeader.k_Length)
                {
                    packetProcessor.Drop();
                    continue;
                }

                // Relay messages are only valid if they come from the Relay server.
                if (!packetProcessor.EndpointRef.Equals(protocolData.ServerData.Endpoint))
                {
                    packetProcessor.Drop();
                    continue;
                }

                var header = packetProcessor.GetPayloadDataRef<RelayMessageHeader>();

                if (!header.IsValid())
                {
                    packetProcessor.Drop();
                    continue;
                }

                switch (header.Type)
                {
                    case RelayMessageType.BindReceived:
                    {
                        packetProcessor.Drop();
                        protocolData.ConnectionStatus = RelayConnectionStatus.Established;
                        break;
                    }
                    case RelayMessageType.Accepted:
                    {
                        if (packetProcessor.Length < RelayMessageAccepted.k_Length)
                        {
                            packetProcessor.Drop();
                            continue;
                        }

                        var acceptedMessage =packetProcessor.GetPayloadDataRef<RelayMessageAccepted>();

                        // An Accepted message can be received only when we requested the connection,
                        // and as we can only connect to the host, only one connection should be present in the list.
                        if (ctx.Relay.Connections.Count == 1)
                        {
                            var connectionId = ctx.Relay.Connections.ConnectionAt(0);

                            if (ctx.Relay.Connections.GetConnectionState(connectionId) == NetworkConnection.State.Connecting)
                            {
                                var newEndpoint = acceptedMessage.FromAllocationId.ToNetworkEndpoint();
                                ctx.Relay.Connections.FinishConnectingFromLocal(ref connectionId);
                                ctx.Relay.Connections.UpdateConnectionAddress(ref connectionId, ref newEndpoint);
                                ctx.Relay.EndpointsHashMap.Add(newEndpoint, connectionId);
                            }
                        }
                        else
                        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                            Debug.LogError("Received a Relay Accepted message but there is not one connection in the list. One and only one connection is expected when initiating a connection using Relay");
#endif
                        }

                        packetProcessor.Drop();
                        break;
                    }
                    case RelayMessageType.Rejected:
                    {
                        Debug.LogError("Relay allocation maximum connected players limit reached.");

                        if (ctx.Relay.Connections.Count == 1)
                        {
                            var connectionId = ctx.Relay.Connections.ConnectionAt(0);

                            if (ctx.Relay.Connections.GetConnectionState(connectionId) == NetworkConnection.State.Connecting)
                            {
                                ctx.Relay.Connections.StartDisconnecting(ref connectionId, Error.DisconnectReason.ClosedByRemote);
                                ctx.Relay.Connections.FinishDisconnecting(ref connectionId);
                                protocolData.ConnectionStatus = RelayConnectionStatus.AllocationInvalid;
                            }
                        }

                        packetProcessor.Drop();
                        break;
                    }
                    case RelayMessageType.Disconnect:
                    {
                        if (packetProcessor.Length < RelayMessageDisconnect.k_Length)
                        {
                            packetProcessor.Drop();
                            continue;
                        }

                        var disconnectMessage =packetProcessor.GetPayloadDataRef<RelayMessageDisconnect>();

                        // else, we received a disconnect request that was not for us, that should not happen.
                        if (disconnectMessage.ToAllocationId == ctx.Relay.ProtocolData.Value.ServerData.AllocationId)
                        {
                            var endpoint = disconnectMessage.FromAllocationId.ToNetworkEndpoint();
                            if (ctx.Relay.EndpointsHashMap.TryGetValue(endpoint, out var connectionId))
                            {
                                ctx.Relay.Connections.StartDisconnecting(ref connectionId, Error.DisconnectReason.ProtocolError);
                                ctx.Relay.Connections.FinishDisconnecting(ref connectionId);
                                ctx.Relay.EndpointsHashMap.Remove(endpoint);
                            }
                        }

                        packetProcessor.Drop();
                        break;
                    }
                    case RelayMessageType.Relay:
                    {
                        if (packetProcessor.Length < RelayMessageRelay.k_Length)
                        {
                            packetProcessor.Drop();
                            continue;
                        }

                        var relayHeader =packetProcessor.RemoveFromPayloadStart<RelayMessageRelay>();
                        if (relayHeader.DataLength != packetProcessor.Length)
                        {
                            packetProcessor.Drop();
                        }
                        else
                        {
                            var destination = relayHeader.ToAllocationId;
                            if (destination != ctx.Relay.ProtocolData.Value.ServerData.AllocationId)
                            {
                                packetProcessor.Drop();
                            }
                            else
                            {
                                var endpoint = relayHeader.FromAllocationId.ToNetworkEndpoint();
                                if (!ctx.Relay.EndpointsHashMap.TryGetValue(endpoint, out var connectionId))
                                {
                                    // Relay does not notify of new connections, so we can only know about them
                                    // when receiving a relay message from a new allocation id.
                                    connectionId = ctx.Relay.Connections.StartConnecting(ref endpoint);
                                    ctx.Relay.Connections.FinishConnectingFromRemote(ref connectionId);
                                    ctx.Relay.EndpointsHashMap.TryAdd(endpoint, connectionId);
                                }
                                packetProcessor.EndpointRef = endpoint;
                                packetProcessor.ConnectionRef = connectionId;
                            }
                        }
                        break;
                    }
                    case RelayMessageType.Error:
                    {
                        if (packetProcessor.Length < RelayMessageError.k_Length)
                        {
                            packetProcessor.Drop();
                            continue;
                        }

                        var errorMessage =packetProcessor.GetPayloadDataRef<RelayMessageError>();
                        errorMessage.LogError();

                        // ClientPlayerMismatch error means our IP has change and we need to rebind.
                        if (errorMessage.ErrorCode == 3)
                        {
                            protocolData.ServerData.IncrementNonce();
                            // Send a (re)Bind message
                            if (ctx.Relay.DeferredSendQueue.EnqueuePacket(out var bindPacket))
                            {
                                RelayMessageBind.Write(ref bindPacket, ref protocolData.ServerData);
                                bindPacket.ConnectionRef = protocolData.UnderlyingConnection;
                                bindPacket.EndpointRef = protocolData.ServerData.Endpoint;
                            }
                        }
                        // Allocation time outs and failure to find the allocation indicate that the allocation
                        // is not valid anymore, and that users will need to recreate a new one.
                        else if (errorMessage.ErrorCode == 1 || errorMessage.ErrorCode == 4)
                        {
                            protocolData.ConnectionStatus = RelayConnectionStatus.AllocationInvalid;
                        }

                        packetProcessor.Drop();
                        break;
                    }
                    default:
                        packetProcessor.Drop();
                        break;
                }

                protocolData.LastReceiveTime = ctx.Time;
            }

            ctx.Relay.ProtocolData.Value = protocolData;
        }

        private static void ProcessRelayServerConnection(ref NetworkLayerContext ctx)
        {
            var protocolData = ctx.Relay.ProtocolData.Value;

            if (protocolData.ConnectionStatus == RelayConnectionStatus.NotEstablished)
            {
                // Initialize the connection start time on first connection attempt.
                if (protocolData.ConnectStartTime == 0)
                    protocolData.ConnectStartTime = ctx.Time;

                var isNewConnection = protocolData.UnderlyingConnection == default;

                // Until we're bound, LastSentTime is the last time we tried to connect/bind.
                var isFirstConnectAttempt = protocolData.LastSentTime == 0;
                var isAttemptTimeoutExpired = ctx.Time - protocolData.LastSentTime > protocolData.ConnectAttemptTimeout;

                // If we're going to try establishing a new connection, mark the time.
                if (isNewConnection && (isFirstConnectAttempt || isAttemptTimeoutExpired))
                {
                    protocolData.LastSentTime = ctx.Time;
                }

                if ((!isNewConnection || isFirstConnectAttempt || isAttemptTimeoutExpired) &&
                    ConnectionListUtility.TryConnect(ref ctx.Relay.UnderlyingConnections, ref protocolData.ServerData.Endpoint, ref protocolData.UnderlyingConnection))
                {
                    if (ctx.Time - protocolData.ConnectStartTime > protocolData.MaxConnectTime)
                    {
                        Debug.LogError("Failed to establish connection with the Relay server (server didn't answer any BIND message).");
                        protocolData.ConnectionStatus = RelayConnectionStatus.AllocationInvalid;
                    }
                    else if (isFirstConnectAttempt || isAttemptTimeoutExpired)
                    {
                        protocolData.LastSentTime = ctx.Time;

                        // Send a Bind message
                        if (ctx.Relay.DeferredSendQueue.EnqueuePacket(out var packetProcessor))
                        {
                            RelayMessageBind.Write(ref packetProcessor, ref protocolData.ServerData);
                            packetProcessor.ConnectionRef = protocolData.UnderlyingConnection;
                            packetProcessor.EndpointRef = protocolData.ServerData.Endpoint;

                            // Increment the nonce so that on the next bind attempt (if any),
                            // we'll be using a new one. This allows reusing the same allocation
                            // on a new driver, since eventually we'll try to bind with a nonce
                            // that had not already been used by a previous driver.
                            protocolData.ServerData.IncrementNonce();
                        }
                    }
                }
            }

            if (protocolData.ConnectionStatus == RelayConnectionStatus.Established)
            {
                var heartbeatTimeout = protocolData.HeartbeatTime;

                // If we haven't sent anything in a while, send a ping.
                if (heartbeatTimeout > 0 && ctx.Time - protocolData.LastSentTime >= heartbeatTimeout)
                {
                    if (ctx.Relay.DeferredSendQueue.EnqueuePacket(out var packetProcessor))
                    {
                        RelayMessagePing.Write(ref packetProcessor, ref protocolData.ServerData.AllocationId);
                        packetProcessor.ConnectionRef = protocolData.UnderlyingConnection;
                        packetProcessor.EndpointRef = protocolData.ServerData.Endpoint;
                    }
                }

                // If we haven't received anything for a while, try to rebind with the Relay
                // server. We need to do this because the server will not answer pings or
                // regular messages with errors if the allocation has timed out. The only way to
                // know about this condition is to attempt to rebind to the server.
                var rebindTimeout = heartbeatTimeout * 3;
                if (heartbeatTimeout > 0 && protocolData.LastReceiveTime > 0 && ctx.Time - protocolData.LastReceiveTime >= rebindTimeout)
                {
                    if (ctx.Relay.DeferredSendQueue.EnqueuePacket(out var packetProcessor))
                    {
                        RelayMessageBind.Write(ref packetProcessor, ref protocolData.ServerData);
                        packetProcessor.ConnectionRef = protocolData.UnderlyingConnection;
                        packetProcessor.EndpointRef = protocolData.ServerData.Endpoint;

                        // Update the last receive time so we don't immediately rebind after.
                        protocolData.LastReceiveTime = ctx.Time;
                    }
                }
            }

            if (UnderlyingConnectionFailed(ref ctx.Relay.UnderlyingConnections, ref protocolData.UnderlyingConnection))
            {
                // If there's still time before the connection timeout, reset the underlying
                // connection ID so that we'll re-attempt an entire new connection on the next
                // update. Otherwise, we must fail the Relay server connection.
                if (ctx.Time - protocolData.ConnectStartTime < protocolData.MaxConnectTime)
                {
                    protocolData.UnderlyingConnection = default;
                }
                else
                {
                    Debug.LogError("Failed to establish connection with the Relay server.");
                    protocolData.ConnectionStatus = RelayConnectionStatus.AllocationInvalid;
                }
            }

            ctx.Relay.ProtocolData.Value = protocolData;
        }

        private static void ProcessConnectionStates(ref NetworkLayerContext ctx)
        {
            var count = ctx.Relay.Connections.Count;
            for (int i = 0; i < count; i++)
            {
                var connectionId = ctx.Relay.Connections.ConnectionAt(i);
                var connectionState = ctx.Relay.Connections.GetConnectionState(connectionId);

                switch (connectionState)
                {
                    case NetworkConnection.State.Disconnecting:
                        ProcessDisconnecting(ref ctx, ref connectionId);
                        break;
                    case NetworkConnection.State.Connecting:
                        ProcessConnecting(ref ctx, ref connectionId);
                        break;
                }
            }
        }

        private static void ProcessDisconnecting(ref NetworkLayerContext ctx, ref ConnectionId connectionId)
        {
            var connectionData = ctx.Relay.ConnectionsData[connectionId];
            var protocolData = ctx.Relay.ProtocolData.Value;

            if (protocolData.ConnectionStatus == RelayConnectionStatus.Established)
            {
                // Send a Disconnect message
                if (ctx.Relay.DeferredSendQueue.EnqueuePacket(out var packetProcessor))
                {
                    var endpoint = ctx.Relay.Connections.GetConnectionEndpoint(connectionId);
                    RelayMessageDisconnect.Write(ref packetProcessor,
                        ref protocolData.ServerData.AllocationId,
                        ref endpoint.AsRelayAllocationId());

                    packetProcessor.ConnectionRef = protocolData.UnderlyingConnection;
                    packetProcessor.EndpointRef = protocolData.ServerData.Endpoint;
                }
            }

            ctx.Relay.Connections.FinishDisconnecting(ref connectionId);

            ctx.Relay.ConnectionsData.ClearData(ref connectionId);
            ctx.Relay.EndpointsHashMap.Remove(ctx.Relay.Connections.GetConnectionEndpoint(connectionId));
        }

        private static void ProcessConnecting(ref NetworkLayerContext ctx, ref ConnectionId connectionId)
        {
            if (ctx.Relay.Connections.Count > 1)
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                Debug.LogError("Connect can only be called once when using Relay");
#endif
                ctx.Relay.Connections.StartDisconnecting(ref connectionId, Error.DisconnectReason.ProtocolError);
                ctx.Relay.Connections.FinishDisconnecting(ref connectionId);
                return;
            }

            var protocolData = ctx.Relay.ProtocolData.Value;
            if (protocolData.ConnectionStatus == RelayConnectionStatus.Established)
            {
                var connectionData = ctx.Relay.ConnectionsData[connectionId];

                if (ctx.Time - connectionData.LastConnectAttempt >= ctx.Relay.ProtocolData.Value.ConnectAttemptTimeout)
                {
                    connectionData.LastConnectAttempt = ctx.Time;
                    ctx.Relay.ConnectionsData[connectionId] = connectionData;

                    // Send a ConnectRequest message
                    if (ctx.Relay.DeferredSendQueue.EnqueuePacket(out var packetProcessor))
                    {
                        RelayMessageConnectRequest.Write(ref packetProcessor,
                            ref protocolData.ServerData.AllocationId,
                            ref protocolData.ServerData.HostConnectionData);

                        packetProcessor.ConnectionRef = protocolData.UnderlyingConnection;
                        packetProcessor.EndpointRef = protocolData.ServerData.Endpoint;
                    }
                }
            }
        }

        private static bool UnderlyingConnectionFailed(ref ConnectionList underlyingConnections, ref ConnectionId underlyingConnection)
        {
            if (!underlyingConnections.IsCreated)
                return false;

            var newDisconnects = underlyingConnections.GetNewDisconnections(Allocator.Temp);
            var count = newDisconnects.Length;

            for (int i = 0; i < count; i++)
            {
                if (newDisconnects[i].Connection == underlyingConnection)
                    return true;
            }

            return false;
        }
    }

#pragma warning disable CS0282
    internal partial struct NetworkLayerContext
    {
        // Layer is optional so this may not be initialized.
        [NativeDisableContainerSafetyRestriction]
        internal RelayLayer.RelayLayerContext Relay;
    }
#pragma warning restore CS0282
}
