using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Mathematics;
using Unity.Networking.Transport.TLS;
using Unity.TLS.LowLevel;
using UnityEngine;

namespace Unity.Networking.Transport
{
    [BurstCompile]
    internal unsafe struct TLSLayer : INetworkLayer
    {
        // The deferred queue has to be quite large because if we fill it up, a bug in UnityTLS
        // causes the session to fail. Once MTT-3971 is fixed, we can lower this value. Although
        // unlike with DTLS, we likely don't want to decrease it too much since with TLS the
        // certificate chains could be much larger and require more deferred sends.
        private const int k_DeferredSendsQueueSize = 64;

        // Padding used by TLS records. Since UnityTLS creates a record everytime we call
        // unitytls_client_send_data, each packet in the send queue must be ready to accomodate the
        // overhead of a TLS record. The overhead is 5 bytes for the record header, 32 bytes for the
        // MAC (typically 20 bytes, but can be 32 in TLS 1.2), and up to 31 bytes to pad to the
        // block size (for block ciphers, which are commonly 16 bytes but can be up to 32 for the
        // ciphers supported by UnityTLS).
        //
        // TODO See if we can limit what UnityTLS is willing to support in terms of ciphers so that
        //      we can reduce this value (we should normally be fine with a value of 40).
        private const int k_TLSPadding = 5 + 32 + 31;

        private const int k_DecryptBufferSize = NetworkParameterConstants.AbsoluteMaxMessageSize * 2;

        internal struct TLSConnectionData
        {
            [NativeDisableUnsafePtrRestriction]
            public Binding.unitytls_client* UnityTLSClientPtr;

            public ConnectionId UnderlyingConnection;

            // Used to delete old half-open connections.
            public long LastHandshakeUpdate;

            // UnityTLS only returns full records when decrypting, so it's possible to receive more
            // than an MTU's worth of data when decrypting a single packet (e.g. if the received
            // packet contains the end of a previous record). This means we can't just replace the
            // received packet's data with its decrypted equivalent (might not be enough room). Thus
            // we decrypt everything in this buffer. What can be fitted inside the packet is then
            // copied there, and any leftovers will be copied in the next packet (which might need
            // to be a newly-enqueued one).
            public fixed byte DecryptBuffer[k_DecryptBufferSize];
            public int DecryptBufferLength;
        }

        internal struct TLSLayerContext
        {
            public ConnectionList Connections;
            public ConnectionList UnderlyingConnections;
            public ConnectionDataMap<TLSConnectionData> ConnectionsData;
            public NativeParallelHashMap<ConnectionId, ConnectionId> UnderlyingIdToCurrentIdMap;
            public UnityTLSConfiguration UnityTLSConfiguration;
            public PacketsQueue DeferredSends;
        }

        public void Initialize(ref ConnectionList connections, ref NetworkLayerContext ctx, ref int padding, out NetworkLayerOperations operations)
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            if (!connections.IsCreated)
                throw new InvalidOperationException("TLS layer expects to have an underlying connection list.");
#endif

            operations = new NetworkLayerOperations
            {
                Dispose = BurstCompiler.CompileFunctionPointer<NetworkLayerOperations.DisposeDelegate>(Dispose),
                Receive = BurstCompiler.CompileFunctionPointer<NetworkLayerOperations.ReceiveDelegate>(Receive),
                Send = BurstCompiler.CompileFunctionPointer<NetworkLayerOperations.SendDelegate>(Send),
            };

            var netConfig = ctx.Settings.GetNetworkConfigParameters();

            ctx.TLS.UnderlyingConnections = connections;
            connections = ctx.TLS.Connections = ConnectionList.Create();
            ctx.TLS.ConnectionsData = new ConnectionDataMap<TLSConnectionData>(1, default(TLSConnectionData), Allocator.Persistent);
            ctx.TLS.UnderlyingIdToCurrentIdMap = new NativeParallelHashMap<ConnectionId, ConnectionId>(1, Allocator.Persistent);
            ctx.TLS.UnityTLSConfiguration = new UnityTLSConfiguration(ref ctx.Settings, SecureTransportProtocol.TLS);
            ctx.TLS.DeferredSends = new PacketsQueue(k_DeferredSendsQueueSize, netConfig.maxMessageSize);

            ctx.TLS.DeferredSends.DefaultDataOffset = padding;

            padding += k_TLSPadding;
        }

        [BurstCompile(DisableDirectCall = true)]
        [AOT.MonoPInvokeCallback(typeof(NetworkLayerOperations.DisposeDelegate))]
        private static void Dispose(ref NetworkLayerContext ctx)
        {
            // Destroy any remaining UnityTLS clients (their memory is managed by UnityTLS).
            for (int i = 0; i < ctx.TLS.ConnectionsData.Length; i++)
            {
                var data = ctx.TLS.ConnectionsData.DataAt(i);
                if (data.UnityTLSClientPtr != null)
                    Binding.unitytls_client_destroy(data.UnityTLSClientPtr);
            }

            ctx.TLS.Connections.Dispose();
            ctx.TLS.ConnectionsData.Dispose();
            ctx.TLS.UnderlyingIdToCurrentIdMap.Dispose();
            ctx.TLS.UnityTLSConfiguration.Dispose();
            ctx.TLS.DeferredSends.Dispose();
        }

        [BurstCompile(DisableDirectCall = true)]
        [AOT.MonoPInvokeCallback(typeof(NetworkLayerOperations.ReceiveDelegate))]
        private static void Receive(ref NetworkLayerContext ctx, ref PacketsQueue queue)
        {
            var callbackContextPtr = ctx.TLS.UnityTLSConfiguration.CallbackContextPtr;
            callbackContextPtr->ReceivedPacket = default;
            callbackContextPtr->SendQueue = ctx.TLS.DeferredSends;
            callbackContextPtr->SendQueueIndex = -1;
            callbackContextPtr->PacketPadding = 0;

            ProcessReceivedMessages(ref ctx, ref queue);
            ProcessUnderlyingConnectionList(ref ctx);
            ProcessConnectionList(ref ctx, ref queue);
        }

        [BurstCompile(DisableDirectCall = true)]
        [AOT.MonoPInvokeCallback(typeof(NetworkLayerOperations.SendDelegate))]
        private static void Send(ref NetworkLayerContext ctx, ref PacketsQueue queue)
        {
            var callbackContextPtr = ctx.TLS.UnityTLSConfiguration.CallbackContextPtr;
            callbackContextPtr->SendQueue = queue;
            callbackContextPtr->PacketPadding = k_TLSPadding;

            var originalSendCount = queue.Count;

            // It's only safe to overwrite packets in the send queue if there are no deferred
            // sends. If there are, then those need to be enqueued before the existing packets
            // in the send queue to preserve the correct ordering (e.g. make sure we send the
            // end of the handshake before the connection request from the layer above).
            var canOverwritePackets = ctx.TLS.DeferredSends.Count == 0;

            // Add all the deferred sends to the send queue (they're already encrypted).
            var deferredCount = ctx.TLS.DeferredSends.Count;
            for (int i = 0; i < deferredCount; i++)
            {
                var deferredPacketProcessor = ctx.TLS.DeferredSends[i];
                if (deferredPacketProcessor.Length == 0)
                    continue;

                if (queue.EnqueuePacket(out var packetProcessor))
                {
                    packetProcessor.EndpointRef = deferredPacketProcessor.EndpointRef;
                    packetProcessor.ConnectionRef = deferredPacketProcessor.ConnectionRef;

                    // Remove the TLS padding from the offset.
                    packetProcessor.SetUnsafeMetadata(0, packetProcessor.Offset - k_TLSPadding);

                    packetProcessor.AppendToPayload(deferredPacketProcessor);
                }
            }

            // Encrypt all the packets in the send queue.
            for (int i = 0; i < originalSendCount; i++)
            {
                var packetProcessor = queue[i];
                if (packetProcessor.Length == 0)
                    continue;

                var connectionId = packetProcessor.ConnectionRef;
                var data = ctx.TLS.ConnectionsData[connectionId];

                if (canOverwritePackets)
                {
                    callbackContextPtr->SendQueueIndex = i;
                    packetProcessor.ConnectionRef = data.UnderlyingConnection;
                }
                else
                {
                    callbackContextPtr->SendQueueIndex = -1;
                    callbackContextPtr->NewPacketsEndpoint = packetProcessor.EndpointRef;
                    callbackContextPtr->NewPacketsConnection = data.UnderlyingConnection;
                }

                var connectionState = ctx.TLS.Connections.GetConnectionState(connectionId);
                var clientPtr = ctx.TLS.ConnectionsData[connectionId].UnityTLSClientPtr;
                if (connectionState != NetworkConnection.State.Connected || clientPtr == null)
                {
                    packetProcessor.Drop();
                    continue;
                }

                var packetPtr = (byte*)packetProcessor.GetUnsafePayloadPtr() + packetProcessor.Offset;
                var result = Binding.unitytls_client_send_data(clientPtr, packetPtr, new UIntPtr((uint)packetProcessor.Length));
                if (result != Binding.UNITYTLS_SUCCESS)
                {
                    Debug.LogError($"Failed to encrypt packet (error: {result}). Likely internal TLS failure. Closing connection.");
                    packetProcessor.Drop();
                }

                // If not overwriting packets we'll have enqueued a whole new one.
                if (!canOverwritePackets)
                    packetProcessor.Drop();
            }

            ctx.TLS.DeferredSends.Clear();
        }

        private static void ProcessReceivedMessages(ref NetworkLayerContext ctx, ref PacketsQueue queue)
        {
            var callbackContextPtr = ctx.TLS.UnityTLSConfiguration.CallbackContextPtr;
            var count = queue.Count;
            for (int i = 0; i < count; i++)
            {
                var packetProcessor = queue[i];

                if (packetProcessor.Length == 0)
                    continue;

                callbackContextPtr->ReceivedPacket = packetProcessor;

                // If we don't know about the underlying connection, then assume this is the
                // first message from a client (a client hello). If it turns out it isn't, then
                // the UnityTLS client will just fail, eventually causing a disconnection.
                if (!ctx.TLS.UnderlyingIdToCurrentIdMap.TryGetValue(packetProcessor.ConnectionRef, out var connectionId))
                {
                    connectionId = ProcessClientHello(ref ctx, ref packetProcessor);
                    // Don't drop the packet, handshake check below will cover that.
                }

                packetProcessor.ConnectionRef = connectionId;

                // If in initial or handshake state, process everything as a handshake message.
                var clientPtr = ctx.TLS.ConnectionsData[connectionId].UnityTLSClientPtr;
                var clientState = Binding.unitytls_client_get_state(clientPtr);
                if (clientState == Binding.UnityTLSClientState_Init || clientState == Binding.UnityTLSClientState_Handshake)
                {
                    ProcessHandshakeMessage(ref ctx, ref packetProcessor);

                    // If there's still data left in the packet, then it's likely actual data
                    // following completion of the handshake. In this case we don't want to go
                    // to the next packet and we want to keep processing it.
                    if (packetProcessor.Length == 0)
                        continue;

                    // Refresh the client state for the check below.
                    clientState = Binding.unitytls_client_get_state(clientPtr);
                }

                // Just ignore any new packets if the client is failed. Let CheckForFailedClient
                // handle it later when we process the connection list.
                if (clientState == Binding.UnityTLSClientState_Fail)
                {
                    packetProcessor.Drop();
                    continue;
                }

                // If we get here then we must be dealing with an actual data message.
                ProcessDataMessage(ref ctx, ref packetProcessor);
            }
        }

        private static ConnectionId ProcessClientHello(ref NetworkLayerContext ctx, ref PacketProcessor packetProcessor)
        {
            var connectionId = ctx.TLS.Connections.StartConnecting(ref packetProcessor.EndpointRef);
            ctx.TLS.UnderlyingIdToCurrentIdMap.Add(packetProcessor.ConnectionRef, connectionId);

            var clientPtr = Binding.unitytls_client_create(Binding.UnityTLSRole_Server, ctx.TLS.UnityTLSConfiguration.ConfigPtr);
            Binding.unitytls_client_init(clientPtr);

            ctx.TLS.ConnectionsData[connectionId] = new TLSConnectionData
            {
                UnityTLSClientPtr = clientPtr,
                UnderlyingConnection = packetProcessor.ConnectionRef,
            };

            return connectionId;
        }

        private static void ProcessHandshakeMessage(ref NetworkLayerContext ctx, ref PacketProcessor packetProcessor)
        {
            var callbackContextPtr = ctx.TLS.UnityTLSConfiguration.CallbackContextPtr;
            var connectionId = packetProcessor.ConnectionRef;
            var data = ctx.TLS.ConnectionsData[connectionId];

            callbackContextPtr->NewPacketsEndpoint = packetProcessor.EndpointRef;
            callbackContextPtr->NewPacketsConnection = data.UnderlyingConnection;

            AdvanceHandshake(data.UnityTLSClientPtr);

            // Update the last handshake update time.
            data.LastHandshakeUpdate = ctx.Time;
            ctx.TLS.ConnectionsData[connectionId] = data;

            // Check if the handshake is over.
            var clientState = Binding.unitytls_client_get_state(data.UnityTLSClientPtr);
            if (clientState == Binding.UnityTLSClientState_Messaging)
            {
                var role = Binding.unitytls_client_get_role(data.UnityTLSClientPtr);
                if (role == Binding.UnityTLSRole_Client)
                    ctx.TLS.Connections.FinishConnectingFromLocal(ref connectionId);
                else
                    ctx.TLS.Connections.FinishConnectingFromRemote(ref connectionId);
            }
        }

        private static void ProcessDataMessage(ref NetworkLayerContext ctx, ref PacketProcessor packetProcessor)
        {
            var originalPacketOffset = packetProcessor.Offset;
            var connectionId = packetProcessor.ConnectionRef;
            var data = ctx.TLS.ConnectionsData[connectionId];

            // The function unitytls_client_read_data exits after reading a single record (or
            // failing to read an full one). Since there could be multiple records per packet,
            // we need to call it until we've fully read the received packet.
            while (packetProcessor.Length > 0)
            {
                // Pointer and length of next available space in decryption buffer.
                var bufferPtr = data.DecryptBuffer + data.DecryptBufferLength;
                var bufferLength = k_DecryptBufferSize - data.DecryptBufferLength;

                var decryptedLength = new UIntPtr();
                var result = Binding.unitytls_client_read_data(
                    data.UnityTLSClientPtr, bufferPtr, new UIntPtr((uint)bufferLength), &decryptedLength);

                var wouldBlock = result == Binding.UNITYTLS_USER_WOULD_BLOCK;
                if (wouldBlock || (result == Binding.UNITYTLS_SUCCESS && decryptedLength.ToUInt32() == 0))
                {
                    // The "would block" error (or a successful return with nothing decrypted)
                    // means UnityTLS saw the beginning of a record but couldn't read it in
                    // full. There can't be anything more to read at this point.
                    break;
                }
                else if (result != Binding.UNITYTLS_SUCCESS)
                {
                    // The error will be picked up in CheckForFailedClient. We don't log an
                    // error here because it might be (and probably is) just an alert message
                    // which UnityTLS unfortunately reports as an error.
                    break;
                }

                data.DecryptBufferLength += (int)decryptedLength.ToUInt32();
            }

            // We've now read the entire packet, now copy the decrypted data back in it.
            packetProcessor.SetUnsafeMetadata(0, originalPacketOffset);
            CopyDecryptBufferToPacket(ref data, ref packetProcessor);

            ctx.TLS.ConnectionsData[connectionId] = data;
        }

        private static void ProcessUnderlyingConnectionList(ref NetworkLayerContext ctx)
        {
            // The only thing we care about in the underlying connection list is disconnections.
            var newlyDisconnecting = ctx.TLS.UnderlyingConnections.GetNewDisconnections(Allocator.Temp);
            var count = newlyDisconnecting.Length;
            for (int i = 0; i < count; i++)
            {
                var underlyingConnectionId = newlyDisconnecting[i].Connection;

                // Happens if we initiated the disconnection.
                if (!ctx.TLS.UnderlyingIdToCurrentIdMap.TryGetValue(underlyingConnectionId, out var connectionId))
                    continue;

                // If our connection is not disconnecting, then it means the layer below
                // triggered the disconnection on its own, so start disconnecting.
                if (ctx.TLS.Connections.GetConnectionState(connectionId) != NetworkConnection.State.Disconnecting)
                    ctx.TLS.Connections.StartDisconnecting(ref connectionId, newlyDisconnecting[i].Reason);

                Disconnect(ref ctx, connectionId);
            }
        }

        private static void ProcessConnectionList(ref NetworkLayerContext ctx, ref PacketsQueue queue)
        {
            var callbackContextPtr = ctx.TLS.UnityTLSConfiguration.CallbackContextPtr;
            var count = ctx.TLS.Connections.Count;
            for (int i = 0; i < count; i++)
            {
                var connectionId = ctx.TLS.Connections.ConnectionAt(i);
                var connectionState = ctx.TLS.Connections.GetConnectionState(connectionId);

                switch (connectionState)
                {
                    case NetworkConnection.State.Connected:
                        HandleConnectedState(ref ctx, ref queue, connectionId);
                        break;
                    case NetworkConnection.State.Connecting:
                        HandleConnectingState(ref ctx, connectionId);
                        break;
                    case NetworkConnection.State.Disconnecting:
                        HandleDisconnectingState(ref ctx, connectionId);
                        break;
                }

                CheckForFailedClient(ref ctx, connectionId);
                CheckForHalfOpenConnection(ref ctx, connectionId);
            }
        }

        private static void HandleConnectedState(ref NetworkLayerContext ctx, ref PacketsQueue queue, ConnectionId connection)
        {
            var data = ctx.TLS.ConnectionsData[connection];

            // Only thing we need to check in the connected state is if we need to enqueue any
            // leftover decrypted data. Note that we don't do anything if we can't enqueue a new
            // packet because it's safe to leave the data in its decryption buffer (we'll just
            // receive it on the next update).
            if (data.DecryptBufferLength > 0 && queue.EnqueuePacket(out var packetProcessor))
            {
                packetProcessor.ConnectionRef = connection;
                packetProcessor.EndpointRef = ctx.TLS.Connections.GetConnectionEndpoint(connection);
                CopyDecryptBufferToPacket(ref data, ref packetProcessor);

                ctx.TLS.ConnectionsData[connection] = data;
            }
        }

        private static void HandleConnectingState(ref NetworkLayerContext ctx, ConnectionId connection)
        {
            var callbackContextPtr = ctx.TLS.UnityTLSConfiguration.CallbackContextPtr;
            var endpoint = ctx.TLS.Connections.GetConnectionEndpoint(connection);
            var underlyingId = ctx.TLS.ConnectionsData[connection].UnderlyingConnection;

            // First we hear of this connection, start connecting on the underlying layer and
            // create the UnityTLS context (we won't use it now, but it'll be there already).
            if (underlyingId == default)
            {
                underlyingId = ctx.TLS.UnderlyingConnections.StartConnecting(ref endpoint);
                ctx.TLS.UnderlyingIdToCurrentIdMap.Add(underlyingId, connection);

                var clientPtr = Binding.unitytls_client_create(Binding.UnityTLSRole_Client, ctx.TLS.UnityTLSConfiguration.ConfigPtr);
                Binding.unitytls_client_init(clientPtr);

                ctx.TLS.ConnectionsData[connection] = new TLSConnectionData
                {
                    UnityTLSClientPtr = clientPtr,
                    UnderlyingConnection = underlyingId,
                    LastHandshakeUpdate = ctx.Time,
                };
            }

            // Make progress on the handshake if underlying connection is completed.
            if (ctx.TLS.UnderlyingConnections.GetConnectionState(underlyingId) == NetworkConnection.State.Connected)
            {
                var clientPtr = ctx.TLS.ConnectionsData[connection].UnityTLSClientPtr;
                var clientState = Binding.unitytls_client_get_state(clientPtr);
                if (clientState == Binding.UnityTLSClientState_Init || clientState == Binding.UnityTLSClientState_Handshake)
                {
                    callbackContextPtr->ReceivedPacket = default;
                    callbackContextPtr->NewPacketsEndpoint = endpoint;
                    callbackContextPtr->NewPacketsConnection = underlyingId;
                    AdvanceHandshake(clientPtr);
                }
            }
        }

        private static void HandleDisconnectingState(ref NetworkLayerContext ctx, ConnectionId connection)
        {
            var underlyingId = ctx.TLS.ConnectionsData[connection].UnderlyingConnection;
            ctx.TLS.UnderlyingConnections.StartDisconnecting(ref underlyingId);
            Disconnect(ref ctx, connection);
        }

        private static void CheckForFailedClient(ref NetworkLayerContext ctx, ConnectionId connection)
        {
            var data = ctx.TLS.ConnectionsData[connection];
            var clientPtr = data.UnityTLSClientPtr;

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
                    Debug.LogError($"TLS handshake failed at step {step} ({DTLSUtilities.DescribeHandshakeStep(step)}). Closing connection.");
                }

                ctx.TLS.UnderlyingConnections.StartDisconnecting(ref data.UnderlyingConnection);
                ctx.TLS.Connections.StartDisconnecting(ref connection, Error.DisconnectReason.AuthenticationFailure);
                Disconnect(ref ctx, connection);
            }
        }

        private static void CheckForHalfOpenConnection(ref NetworkLayerContext ctx, ConnectionId connection)
        {
            var data = ctx.TLS.ConnectionsData[connection];

            if (data.UnityTLSClientPtr == null)
                return;

            var clientState = Binding.unitytls_client_get_state(data.UnityTLSClientPtr);
            if (clientState != Binding.UnityTLSClientState_Init && clientState != Binding.UnityTLSClientState_Handshake)
                return;

            // We pick the maximum handshake timeout as our half-open disconnect timeout since after
            // that point, there is no progress possible anymore on the handshake.
            var netConfig = ctx.Settings.GetNetworkConfigParameters();
            var halfOpenDisconnectTimeout = netConfig.maxConnectAttempts * netConfig.connectTimeoutMS;
            if (ctx.Time - data.LastHandshakeUpdate > halfOpenDisconnectTimeout)
            {
                ctx.TLS.UnderlyingConnections.StartDisconnecting(ref data.UnderlyingConnection);
                ctx.TLS.Connections.StartDisconnecting(ref connection, Error.DisconnectReason.Timeout);
                Disconnect(ref ctx, connection);
            }
        }

        private static void CopyDecryptBufferToPacket(ref TLSConnectionData data, ref PacketProcessor packetProcessor)
        {
            fixed(byte* decryptBuffer = data.DecryptBuffer)
            {
                var copyLength = math.min(packetProcessor.BytesAvailableAtEnd, data.DecryptBufferLength);
                packetProcessor.AppendToPayload(decryptBuffer, copyLength);
                data.DecryptBufferLength -= copyLength;

                // If there's still data in the decryption buffer, copy it to the beginning.
                if (data.DecryptBufferLength > 0)
                {
                    UnsafeUtility.MemMove(decryptBuffer, decryptBuffer + copyLength, data.DecryptBufferLength);
                }
            }
        }

        private static void AdvanceHandshake(Binding.unitytls_client* clientPtr)
        {
            while (Binding.unitytls_client_handshake(clientPtr) == Binding.UNITYTLS_HANDSHAKE_STEP);
        }

        private static void Disconnect(ref NetworkLayerContext ctx, ConnectionId connection)
        {
            var data = ctx.TLS.ConnectionsData[connection];
            if (data.UnityTLSClientPtr != null)
                Binding.unitytls_client_destroy(data.UnityTLSClientPtr);

            ctx.TLS.UnderlyingIdToCurrentIdMap.Remove(data.UnderlyingConnection);
            ctx.TLS.ConnectionsData.ClearData(ref connection);
            ctx.TLS.Connections.FinishDisconnecting(ref connection);
        }
    }

#pragma warning disable CS0282
    internal partial struct NetworkLayerContext
    {
        // Layer is optional so this may not be initialized.
        [NativeDisableContainerSafetyRestriction]
        internal TLSLayer.TLSLayerContext TLS;
    }
#pragma warning restore CS0282
}
