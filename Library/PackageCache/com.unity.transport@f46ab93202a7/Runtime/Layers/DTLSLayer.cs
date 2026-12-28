using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.Networking.Transport.TLS;
using Unity.Networking.Transport.Relay;
using Unity.TLS.LowLevel;
using UnityEngine;

namespace Unity.Networking.Transport
{
    [BurstCompile]
    internal unsafe struct DTLSLayer : INetworkLayer
    {
        // The deferred queue has to be quite large because if we fill it up, a bug in UnityTLS
        // causes the session to fail. Once MTT-3971 is fixed, we can lower this value.
        private const int k_DeferredSendsQueueSize = 64;

        private const int k_DTLSPaddingWithoutRelay = 29;
        private const int k_DTLSPaddingWithRelay = 37;

        internal struct DTLSLayerContext
        {
            public ConnectionList Connections;
            public ConnectionDataMap<DTLSConnectionData> ConnectionsData;
            public NativeParallelHashMap<NetworkEndpoint, ConnectionId> EndpointToConnectionMap;
            public UnityTLSConfiguration UnityTLSConfiguration;
            public PacketsQueue DeferredSends;
            public int DTLSPadding;
        }

        internal struct DTLSConnectionData
        {
            [NativeDisableUnsafePtrRestriction]
            public Binding.unitytls_client* UnityTLSClientPtr;

            // Client being used for device reconnection. Will replace UnityTLSClientPtr if we
            // actually get a response from the server on this new session.
            [NativeDisableUnsafePtrRestriction]
            public Binding.unitytls_client* ReconnectionClientPtr;

            // Tracks the last time progress was made on the DTLS handshake. Used to delete
            // half-open connections after a while (important for servers since an attacker could
            // just send a ton of client hellos to fill up the connection list).
            public long LastHandshakeUpdate;

            // Tracks the last time a packet was received on this connection. Only used to determine
            // when to initiate device reconnection.
            public long LastReceive;
        }

        public void Initialize(ref ConnectionList connections, ref NetworkLayerContext ctx, ref int padding, out NetworkLayerOperations operations)
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            if (connections.IsCreated)
                throw new InvalidOperationException("DTLS layer doesn't support having an underlying connection list.");
#endif

            operations = new NetworkLayerOperations
            {
                Dispose = BurstCompiler.CompileFunctionPointer<NetworkLayerOperations.DisposeDelegate>(Dispose),
                Receive = BurstCompiler.CompileFunctionPointer<NetworkLayerOperations.ReceiveDelegate>(Receive),
                Send = BurstCompiler.CompileFunctionPointer<NetworkLayerOperations.SendDelegate>(Send),
            };

            var netConfig = ctx.Settings.GetNetworkConfigParameters();
            var mtu = (ushort)(netConfig.maxMessageSize - padding);

            connections = ctx.DTLS.Connections = ConnectionList.Create();
            ctx.DTLS.ConnectionsData = new ConnectionDataMap<DTLSConnectionData>(1, default(DTLSConnectionData), Allocator.Persistent);
            ctx.DTLS.EndpointToConnectionMap = new NativeParallelHashMap<NetworkEndpoint, ConnectionId>(1, Allocator.Persistent);
            ctx.DTLS.UnityTLSConfiguration = new UnityTLSConfiguration(ref ctx.Settings, SecureTransportProtocol.DTLS, mtu);
            ctx.DTLS.DeferredSends = new PacketsQueue(k_DeferredSendsQueueSize, netConfig.maxMessageSize);

            ctx.DTLS.DeferredSends.DefaultDataOffset = padding;

            ctx.DTLS.DTLSPadding = ctx.Settings.TryGet<RelayNetworkParameter>(out _) ? k_DTLSPaddingWithRelay : k_DTLSPaddingWithoutRelay;

            padding += ctx.DTLS.DTLSPadding;
        }

        [BurstCompile(DisableDirectCall = true)]
        [AOT.MonoPInvokeCallback(typeof(NetworkLayerOperations.DisposeDelegate))]
        private static void Dispose(ref NetworkLayerContext ctx)
        {
            // Destroy any remaining UnityTLS clients (their memory is managed by UnityTLS).
            for (int i = 0; i < ctx.DTLS.ConnectionsData.Length; i++)
            {
                var data = ctx.DTLS.ConnectionsData.DataAt(i);
                if (data.UnityTLSClientPtr != null)
                    Binding.unitytls_client_destroy(data.UnityTLSClientPtr);
                if (data.ReconnectionClientPtr != null)
                    Binding.unitytls_client_destroy(data.ReconnectionClientPtr);
            }

            ctx.DTLS.Connections.Dispose();
            ctx.DTLS.ConnectionsData.Dispose();
            ctx.DTLS.EndpointToConnectionMap.Dispose();
            ctx.DTLS.UnityTLSConfiguration.Dispose();
            ctx.DTLS.DeferredSends.Dispose();
        }

        [BurstCompile(DisableDirectCall = true)]
        [AOT.MonoPInvokeCallback(typeof(NetworkLayerOperations.ReceiveDelegate))]
        private static void Receive(ref NetworkLayerContext ctx, ref PacketsQueue queue)
        {
            var callbackContextPtr = ctx.DTLS.UnityTLSConfiguration.CallbackContextPtr;

            callbackContextPtr->ReceivedPacket = default;
            callbackContextPtr->SendQueue = ctx.DTLS.DeferredSends;
            callbackContextPtr->SendQueueIndex = -1;
            callbackContextPtr->PacketPadding = 0;

            ProcessReceivedMessages(ref ctx, ref queue);
            ProcessConnectionList(ref ctx);
        }

        [BurstCompile(DisableDirectCall = true)]
        [AOT.MonoPInvokeCallback(typeof(NetworkLayerOperations.SendDelegate))]
        private static void Send(ref NetworkLayerContext ctx, ref PacketsQueue queue)
        {
            var callbackContextPtr = ctx.DTLS.UnityTLSConfiguration.CallbackContextPtr;
            callbackContextPtr->SendQueue = queue;
            callbackContextPtr->PacketPadding = ctx.DTLS.DTLSPadding;

            // Encrypt all packets in the send queue.
            var sendCount = queue.Count;
            for (int i = 0; i < sendCount; i++)
            {
                var packetProcessor = queue[i];
                if (packetProcessor.Length == 0)
                    continue;

                callbackContextPtr->SendQueueIndex = i;

                if (!ctx.DTLS.EndpointToConnectionMap.TryGetValue(packetProcessor.EndpointRef, out var connectionId))
                {
                    packetProcessor.Drop();
                    continue;
                }

                var clientPtr = ctx.DTLS.ConnectionsData[connectionId].UnityTLSClientPtr;
                var packetPtr = (byte*)packetProcessor.GetUnsafePayloadPtr() + packetProcessor.Offset;

                // Only way this can happen is if we're reconnecting.
                var clientState = Binding.unitytls_client_get_state(clientPtr);
                if (clientState != Binding.UnityTLSClientState_Messaging)
                {
                    packetProcessor.Drop();
                    continue;
                }

                var result = Binding.unitytls_client_send_data(clientPtr, packetPtr, new UIntPtr((uint)packetProcessor.Length));
                if (result != Binding.UNITYTLS_SUCCESS)
                {
                    Debug.LogError($"Failed to encrypt packet (error: {result}). Likely internal DTLS failure. Closing connection.");
                    packetProcessor.Drop();
                }
            }

            // Add all the deferred sends to the send queue (they're already encrypted).
            var deferredCount = ctx.DTLS.DeferredSends.Count;
            for (int i = 0; i < deferredCount; i++)
            {
                var deferredPacketProcessor = ctx.DTLS.DeferredSends[i];
                if (deferredPacketProcessor.Length == 0)
                    continue;

                if (queue.EnqueuePacket(out var packetProcessor))
                {
                    packetProcessor.EndpointRef = deferredPacketProcessor.EndpointRef;
                    packetProcessor.ConnectionRef = deferredPacketProcessor.ConnectionRef;

                    // Remove the DTLS padding from the offset.
                    packetProcessor.SetUnsafeMetadata(0, packetProcessor.Offset - ctx.DTLS.DTLSPadding);

                    packetProcessor.AppendToPayload(deferredPacketProcessor);
                }
            }

            ctx.DTLS.DeferredSends.Clear();
        }

        private static void ProcessReceivedMessages(ref NetworkLayerContext ctx, ref PacketsQueue queue)
        {
            var count = queue.Count;
            for (int i = 0; i < count; i++)
            {
                var packetProcessor = queue[i];
                if (packetProcessor.Length == 0)
                    continue;

                ctx.DTLS.UnityTLSConfiguration.CallbackContextPtr->ReceivedPacket = packetProcessor;

                if (DTLSUtilities.IsClientHello(ref packetProcessor))
                {
                    ProcessClientHello(ref ctx, packetProcessor.EndpointRef);
                    // Don't drop the packet, handshake check below will cover that.
                }

                // Check if packet is from a known endpoint. Drop if not.
                if (!ctx.DTLS.EndpointToConnectionMap.TryGetValue(packetProcessor.EndpointRef, out var connectionId))
                {
                    packetProcessor.Drop();
                    continue;
                }

                UpdateLastReceiveTime(ref ctx, connectionId);
                HandlePossibleReconnection(ref ctx, connectionId, packetProcessor);

                var clientPtr = ctx.DTLS.ConnectionsData[connectionId].UnityTLSClientPtr;
                if (clientPtr == null)
                {
                    // Can happen if HandlePossibleReconnection decided we can't reconnect.
                    packetProcessor.Drop();
                    continue;
                }

                packetProcessor.ConnectionRef = connectionId;

                // If in initial or handshake state, process everything as a handshake message.
                var clientState = Binding.unitytls_client_get_state(clientPtr);
                if (clientState == Binding.UnityTLSClientState_Init || clientState == Binding.UnityTLSClientState_Handshake)
                {
                    ProcessHandshakeMessage(ref ctx, packetProcessor);
                    packetProcessor.Drop();
                    continue;
                }

                // If we get here then we have a data message (or some irrelevant garbage).
                ProcessDataMessage(ref ctx, ref queue, packetProcessor);
            }
        }

        private static void ProcessClientHello(ref NetworkLayerContext ctx, NetworkEndpoint fromEndpoint)
        {
            // If the Client Hello is from a known endpoint, we want to set the cookie info again
            // since it gets cleared by UnityTLS when failing hello verification. If the endpoint is
            // unknown, then we're dealing with a brand new session.
            if (ctx.DTLS.EndpointToConnectionMap.TryGetValue(fromEndpoint, out var connectionId))
            {
                var data = ctx.DTLS.ConnectionsData[connectionId];
                Binding.unitytls_client_set_cookie_info(data.UnityTLSClientPtr, fromEndpoint.RawAddressPtr, fromEndpoint.Length);
            }
            else
            {
                connectionId = ctx.DTLS.Connections.StartConnecting(ref fromEndpoint);
                ctx.DTLS.EndpointToConnectionMap.Add(fromEndpoint, connectionId);

                var clientPtr = Binding.unitytls_client_create(Binding.UnityTLSRole_Server, ctx.DTLS.UnityTLSConfiguration.ConfigPtr);
                Binding.unitytls_client_init(clientPtr);
                Binding.unitytls_client_set_cookie_info(clientPtr, fromEndpoint.RawAddressPtr, fromEndpoint.Length);

                ctx.DTLS.ConnectionsData[connectionId] = new DTLSConnectionData { UnityTLSClientPtr = clientPtr };
            }
        }

        private static void ProcessHandshakeMessage(ref NetworkLayerContext ctx, PacketProcessor packetProcessor)
        {
            var connectionId = packetProcessor.ConnectionRef;
            var data = ctx.DTLS.ConnectionsData[connectionId];

            ctx.DTLS.UnityTLSConfiguration.CallbackContextPtr->NewPacketsEndpoint = packetProcessor.EndpointRef;

            AdvanceHandshake(data.UnityTLSClientPtr);

            // Update the last handshake update time.
            data.LastHandshakeUpdate = ctx.Time;
            ctx.DTLS.ConnectionsData[connectionId] = data;

            // Check if the handshake is over.
            var clientState = Binding.unitytls_client_get_state(data.UnityTLSClientPtr);
            if (clientState == Binding.UnityTLSClientState_Messaging)
            {
                var role = Binding.unitytls_client_get_role(data.UnityTLSClientPtr);
                if (role == Binding.UnityTLSRole_Client)
                    ctx.DTLS.Connections.FinishConnectingFromLocal(ref connectionId);
                else
                    ctx.DTLS.Connections.FinishConnectingFromRemote(ref connectionId);
            }
        }

        private static void ProcessDataMessage(ref NetworkLayerContext ctx, ref PacketsQueue queue, PacketProcessor packetProcessor)
        {
            var connectionId = packetProcessor.ConnectionRef;
            var originalPacketOffset = packetProcessor.Offset;

            // UnityTLS is going to read the encrypted packet directly from the packet processor.
            // Since it can't write the decrypted data in the same place, we need to create a
            // temporary buffer to store that data.
            var tempBuffer = new NativeArray<byte>(queue.PayloadCapacity, Allocator.Temp);

            var decryptedLength = new UIntPtr();
            var result = Binding.unitytls_client_read_data(ctx.DTLS.ConnectionsData[connectionId].UnityTLSClientPtr,
                (byte*)tempBuffer.GetUnsafePtr(), new UIntPtr((uint)tempBuffer.Length), &decryptedLength);

            if (result == Binding.UNITYTLS_SUCCESS)
            {
                packetProcessor.SetUnsafeMetadata(0, originalPacketOffset);
                packetProcessor.AppendToPayload(tempBuffer.GetUnsafePtr(), (int)decryptedLength.ToUInt32());
            }
            else
            {
                // Probably irrelevant garbage. Drop the packet silently. We don't want to log here
                // since this could be used to flood the logs with errors. If this is an actual
                // failure in UnityTLS that would require disconnecting, then all future receives
                // will also fail and the connection will eventually timeout.
                packetProcessor.Drop();
            }
        }

        private static void HandlePossibleReconnection(ref NetworkLayerContext ctx, ConnectionId connection, PacketProcessor packetProcessor)
        {
            var data = ctx.DTLS.ConnectionsData[connection];
            if (data.ReconnectionClientPtr == null)
                return;

            // When it comes to reconnection, there are basically two scenarios: our IP address has
            // changed, or it hasn't. If the our IP address has changed, then we need to create a
            // new DTLS session with the new address. If it hasn't changed, then we need to maintain
            // our existing one (we can't create a new one since the server will see any traffic
            // from us as coming from the old session).
            //
            // This is why when we detect a need for reconnection, we create a whole new DTLS
            // session on the side (ReconnectionClientPtr). If we get an answer from the server on
            // that session (if we get a Server Hello or Hello Verify Request), we know we changed
            // IP address and start using the new session. If we get an alert message instead, then
            // it likely means we can't reconnect to the server anyway so close the connection. If
            // we get anything else, then this is likely traffic from the existing session and we
            // know we don't have to reconnect.

            if (DTLSUtilities.IsServerHello(ref packetProcessor) || DTLSUtilities.IsHelloVerifyRequest(ref packetProcessor))
            {
                // Switch to the new session.
                Binding.unitytls_client_destroy(data.UnityTLSClientPtr);
                data.UnityTLSClientPtr = data.ReconnectionClientPtr;
                data.ReconnectionClientPtr = null;
                ctx.DTLS.ConnectionsData[connection] = data;
            }
            else if (DTLSUtilities.IsAlert(ref packetProcessor))
            {
                // Authentication failure is not really correct, but there's nothing better.
                ctx.DTLS.Connections.StartDisconnecting(ref connection, Error.DisconnectReason.AuthenticationFailure);
                Disconnect(ref ctx, connection);
            }
            else
            {
                Binding.unitytls_client_destroy(data.ReconnectionClientPtr);
                data.ReconnectionClientPtr = null;
                ctx.DTLS.ConnectionsData[connection] = data;
            }
        }

        private static void ProcessConnectionList(ref NetworkLayerContext ctx)
        {
            var count = ctx.DTLS.Connections.Count;
            for (int i = 0; i < count; i++)
            {
                var connectionId = ctx.DTLS.Connections.ConnectionAt(i);

                HandleConnectionState(ref ctx, connectionId);
                CheckForFailedClient(ref ctx, connectionId);
                CheckForHalfOpenConnection(ref ctx, connectionId);
                CheckForReconnection(ref ctx, connectionId);
            }
        }

        private static void HandleConnectionState(ref NetworkLayerContext ctx, ConnectionId connection)
        {
            var connectionEndpoint = ctx.DTLS.Connections.GetConnectionEndpoint(connection);
            var connectionState = ctx.DTLS.Connections.GetConnectionState(connection);

            switch (connectionState)
            {
                case NetworkConnection.State.Connecting:
                    if (ctx.DTLS.EndpointToConnectionMap.TryAdd(connectionEndpoint, connection))
                    {
                        var clientPtr = Binding.unitytls_client_create(Binding.UnityTLSRole_Client, ctx.DTLS.UnityTLSConfiguration.ConfigPtr);
                        Binding.unitytls_client_init(clientPtr);

                        ctx.DTLS.ConnectionsData[connection] = new DTLSConnectionData
                        {
                            UnityTLSClientPtr = clientPtr,
                            LastHandshakeUpdate = ctx.Time
                        };
                    }

                    // No matter if the connection is newly-connected or not, try to make progress
                    // on the handshake (e.g. with Client Hello resends). Don't do so on a failed
                    // client since UnityTLS would restart the handshake and clear the failure.
                    var connectingClientPtr = ctx.DTLS.ConnectionsData[connection].UnityTLSClientPtr;
                    var clientState = Binding.unitytls_client_get_state(connectingClientPtr);
                    if (clientState == Binding.UnityTLSClientState_Init || clientState == Binding.UnityTLSClientState_Handshake)
                    {
                        ctx.DTLS.UnityTLSConfiguration.CallbackContextPtr->ReceivedPacket = default;
                        ctx.DTLS.UnityTLSConfiguration.CallbackContextPtr->NewPacketsEndpoint = connectionEndpoint;
                        AdvanceHandshake(connectingClientPtr);
                    }

                    break;
                case NetworkConnection.State.Disconnecting:
                    Disconnect(ref ctx, connection);
                    break;
            }
        }

        private static void CheckForFailedClient(ref NetworkLayerContext ctx, ConnectionId connection)
        {
            var clientPtr = ctx.DTLS.ConnectionsData[connection].UnityTLSClientPtr;
            if (clientPtr == null)
                return;

            ulong dummy;
            var errorState = Binding.unitytls_client_get_errorsState(clientPtr, &dummy);
            var clientState = Binding.unitytls_client_get_state(clientPtr);

            if (errorState != Binding.UNITYTLS_SUCCESS || clientState == Binding.UnityTLSClientState_Fail)
            {
                // The only way to get a failed client is because of a failed handshake.
                if (clientState == Binding.UnityTLSClientState_Fail)
                {
                    var step = Binding.unitytls_client_get_handshake_state(clientPtr);
                    Debug.LogError($"DTLS handshake failed at step {step} ({DTLSUtilities.DescribeHandshakeStep(step)}). Closing connection.");
                }

                ctx.DTLS.Connections.StartDisconnecting(ref connection, Error.DisconnectReason.AuthenticationFailure);
                Disconnect(ref ctx, connection);
            }
        }

        private static void CheckForHalfOpenConnection(ref NetworkLayerContext ctx, ConnectionId connection)
        {
            var clientPtr = ctx.DTLS.ConnectionsData[connection].UnityTLSClientPtr;
            if (clientPtr == null)
                return;

            // Check client state; Init and Handshake state means a half-open connection.
            var clientState = Binding.unitytls_client_get_state(clientPtr);
            if (clientState != Binding.UnityTLSClientState_Init && clientState != Binding.UnityTLSClientState_Handshake)
                return;

            // Check if connection has been half-open for too long.
            var netConfig = ctx.Settings.GetNetworkConfigParameters();
            var halfOpenTImeout = (netConfig.maxConnectAttempts + 1) * netConfig.connectTimeoutMS;
            var lastHandshakeUpdate = ctx.DTLS.ConnectionsData[connection].LastHandshakeUpdate;
            if (ctx.Time - lastHandshakeUpdate > halfOpenTImeout)
            {
                ctx.DTLS.Connections.StartDisconnecting(ref connection, Error.DisconnectReason.Timeout);
                Disconnect(ref ctx, connection);
            }
        }

        private static void CheckForReconnection(ref NetworkLayerContext ctx, ConnectionId connection)
        {
            var data = ctx.DTLS.ConnectionsData[connection];
            if (data.UnityTLSClientPtr == null)
                return;

            // Already reconnecting.
            if (data.ReconnectionClientPtr != null)
            {
                // Advancing the handshake allows us to resend Client Hellos that are lost.
                ctx.DTLS.UnityTLSConfiguration.CallbackContextPtr->ReceivedPacket = default;
                ctx.DTLS.UnityTLSConfiguration.CallbackContextPtr->NewPacketsEndpoint = ctx.DTLS.Connections.GetConnectionEndpoint(connection);
                AdvanceHandshake(data.ReconnectionClientPtr);
                return;
            }

            // No reconnection for servers.
            var role = Binding.unitytls_client_get_role(data.UnityTLSClientPtr);
            if (role == Binding.UnityTLSRole_Server)
                return;

            // Check if we have not received anything for too long and we have to reconnect.
            var reconnectionTimeout = ctx.Settings.GetNetworkConfigParameters().reconnectionTimeoutMS;
            if (data.LastReceive > 0 && reconnectionTimeout > 0 && ctx.Time - data.LastReceive > reconnectionTimeout)
            {
                data.ReconnectionClientPtr = Binding.unitytls_client_create(Binding.UnityTLSRole_Client, ctx.DTLS.UnityTLSConfiguration.ConfigPtr);
                Binding.unitytls_client_init(data.ReconnectionClientPtr);

                ctx.DTLS.UnityTLSConfiguration.CallbackContextPtr->ReceivedPacket = default;
                ctx.DTLS.UnityTLSConfiguration.CallbackContextPtr->NewPacketsEndpoint = ctx.DTLS.Connections.GetConnectionEndpoint(connection);
                AdvanceHandshake(data.ReconnectionClientPtr);

                ctx.DTLS.ConnectionsData[connection] = data;
            }
        }

        private static void UpdateLastReceiveTime(ref NetworkLayerContext ctx, ConnectionId connection)
        {
            var data = ctx.DTLS.ConnectionsData[connection];
            data.LastReceive = ctx.Time;
            ctx.DTLS.ConnectionsData[connection] = data;
        }

        private static void Disconnect(ref NetworkLayerContext ctx, ConnectionId connection)
        {
            ctx.DTLS.EndpointToConnectionMap.Remove(ctx.DTLS.Connections.GetConnectionEndpoint(connection));
            ctx.DTLS.Connections.FinishDisconnecting(ref connection);

            var data = ctx.DTLS.ConnectionsData[connection];
            if (data.UnityTLSClientPtr != null)
                Binding.unitytls_client_destroy(data.UnityTLSClientPtr);
            if (data.ReconnectionClientPtr != null)
                Binding.unitytls_client_destroy(data.ReconnectionClientPtr);

            ctx.DTLS.ConnectionsData.ClearData(ref connection);
        }

        private static void AdvanceHandshake(Binding.unitytls_client* clientPtr)
        {
            while (Binding.unitytls_client_handshake(clientPtr) == Binding.UNITYTLS_HANDSHAKE_STEP);
        }
    }

#pragma warning disable CS0282
    internal partial struct NetworkLayerContext
    {
        // Layer is optional so this may not be initialized.
        [NativeDisableContainerSafetyRestriction]
        internal DTLSLayer.DTLSLayerContext DTLS;
    }
#pragma warning restore CS0282
}
