#if !UNITY_WEBGL || UNITY_EDITOR
using System;
using System.Diagnostics;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Networking.Transport.Utilities;
using UnityEngine;

namespace Unity.Networking.Transport
{
    [BurstCompile]
    internal unsafe struct WebSocketLayer : INetworkLayer
    {
        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        static void Warn(string msg) =>  UnityEngine.Debug.LogWarning(msg);

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        static void WarnIf(bool condition, string msg) { if (condition) UnityEngine.Debug.LogWarning(msg); }

        internal struct ConnectionData
        {
            public ConnectionId UnderlyingConnectionId;

            public WebSocket.State WebSocketState;
            public WebSocket.Role Role;

            public WebSocket.Buffer SendBuffer;
            public WebSocket.Buffer RecvBuffer;

            public WebSocket.Payload RecvPayload;

            private byte isReceivingPayload;
            public bool IsReceivingPayload
            {
                get => isReceivingPayload > 0;
                set => isReceivingPayload = (byte)(value ? 1 : 0);
            }

            private byte isWaitingForPong;
            public bool IsWaitingForPong
            {
                get => isWaitingForPong > 0;
                set => isWaitingForPong = (byte)(value ? 1 : 0);
            }

            public WebSocket.Keys Keys;

            public long CreateTimeStamp;
            public long CloseTimeStamp;
            public long ReceiveTimeStamp;

            public bool IsClient => Role == WebSocket.Role.Client;
        }

        internal struct WebSocketLayerContext
        {
            public ConnectionList Connections;
            public ConnectionList UnderlyingConnections;
            public ConnectionDataMap<ConnectionData> ConnectionMap;
            public ConnectionDataMap<ConnectionId> UnderlyingConnectionMap;
        }

        public void Initialize(ref ConnectionList connections, ref NetworkLayerContext ctx, ref int padding, out NetworkLayerOperations operations)
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            if (!connections.IsCreated)
                throw new InvalidOperationException($"{GetType().Name} requires an underlying connection list to track packets.");
#endif

            operations = new NetworkLayerOperations
            {
                Dispose = BurstCompiler.CompileFunctionPointer<NetworkLayerOperations.DisposeDelegate>(Dispose),
                Receive = BurstCompiler.CompileFunctionPointer<NetworkLayerOperations.ReceiveDelegate>(Receive),
                Send = BurstCompiler.CompileFunctionPointer<NetworkLayerOperations.SendDelegate>(Send),
            };

            padding += WebSocket.MaxHeaderSize;

            ctx.WebSocket.UnderlyingConnections = connections;
            ctx.WebSocket.Connections = connections = ConnectionList.Create();
            ctx.WebSocket.ConnectionMap = new ConnectionDataMap<ConnectionData>(1, default, Allocator.Persistent);
            ctx.WebSocket.UnderlyingConnectionMap = new ConnectionDataMap<ConnectionId>(1, default, Allocator.Persistent);
        }

        [BurstCompile(DisableDirectCall = true)]
        [AOT.MonoPInvokeCallback(typeof(NetworkLayerOperations.DisposeDelegate))]
        private static void Dispose(ref NetworkLayerContext ctx)
        {
            ctx.WebSocket.Connections.Dispose();
            ctx.WebSocket.ConnectionMap.Dispose();
            ctx.WebSocket.UnderlyingConnectionMap.Dispose();
        }

        [BurstCompile(DisableDirectCall = true)]
        [AOT.MonoPInvokeCallback(typeof(NetworkLayerOperations.ReceiveDelegate))]
        private static void Receive(ref NetworkLayerContext ctx, ref PacketsQueue queue)
        {
            ProcessReceivedMessages(ref ctx, ref queue);
            ProcessUnderlyingDisconnections(ref ctx);
            ProcessConnectionStates(ref ctx);
        }

        [BurstCompile(DisableDirectCall = true)]
        [AOT.MonoPInvokeCallback(typeof(NetworkLayerOperations.SendDelegate))]
        private static void Send(ref NetworkLayerContext ctx, ref PacketsQueue queue)
        {
            if (!ctx.WebSocket.UnderlyingConnections.IsCreated)
                return;

            var rand = new Mathematics.Random((uint)TimerHelpers.GetTicks());

            // Process all data messages
            var count = queue.Count;
            for (int i = 0; i < count; i++)
            {
                var packetProcessor = queue[i];
                // Don't send empty packets or packets larger than we can receive on the other side.
                if (packetProcessor.Length == 0 || (ushort)packetProcessor.Length > (queue.PayloadCapacity - WebSocket.MaxHeaderSize))
                    continue;

                var connectionId = packetProcessor.ConnectionRef;
                var connectionState = ctx.WebSocket.Connections.GetConnectionState(connectionId);

                // RFC6455 says we can only send data in the OPEN state but the layers assume they are allowed to
                // send packets even if starting a disconnection right in the next line so let packets go through
                // while a CLOSE hasn't been sent.
                var connectionData = ctx.WebSocket.ConnectionMap[connectionId];
                packetProcessor.ConnectionRef = connectionData.UnderlyingConnectionId;
                if ((connectionState == NetworkConnection.State.Connected && connectionData.WebSocketState == WebSocket.State.Open)
                    || (connectionState == NetworkConnection.State.Disconnecting && connectionData.WebSocketState != WebSocket.State.Closing))
                {
                    if (!WebSocket.Binary(ref packetProcessor, connectionData.IsClient, rand.NextUInt()))
                    {
                        Warn("Failed to encode send packet");
                        packetProcessor.Drop();
                    }
                }
                else
                {
                    packetProcessor.Drop();
                }
            }

            // Send buffered handshake packets. User data is packed directly into WebSocket Binary packets above
            // because packets from the upper layer are guaranteed to be no greater than
            // SendQueue.PayloadCapacity - WebSocket.MaxHeaderSize bytes.
            count = ctx.WebSocket.Connections.Count;
            for (int i  = 0; i < count; i++)
            {
                var connectionId = ctx.WebSocket.Connections.ConnectionAt(i);
                var connectionState = ctx.WebSocket.Connections.GetConnectionState(connectionId);

                if (connectionState == NetworkConnection.State.Disconnected)
                    continue;

                var connectionData = ctx.WebSocket.ConnectionMap[connectionId];

                // Send buffered WebSocket packets in possibly multiple MTU-sized packets. In theory, the loop
                // might have to stall if the send queue becomes full but this is extremely unlikely. The send
                // buffer should always have one (or more) complete packets to be transmitted.
                var total = connectionData.SendBuffer.Length;
                var pending = total;
                var endpoint = ctx.WebSocket.Connections.GetConnectionEndpoint(connectionId);
                while (pending > 0 && queue.EnqueuePacket(out var packetProcessor))
                {
                    packetProcessor.ConnectionRef = connectionData.UnderlyingConnectionId;
                    packetProcessor.EndpointRef = endpoint;

                    // Pack the maximum possible amount of bytes from the send buffer into a packet. Must deduct
                    // the size of the header saved in the packet for this layer because the send buffer already
                    // contains both header and payload data.
                    var offset = packetProcessor.Offset - WebSocket.MaxHeaderSize;
                    var nbytes = Math.Min(pending, packetProcessor.BytesAvailableAtEnd + WebSocket.MaxHeaderSize);
                    packetProcessor.SetUnsafeMetadata(0, offset);
                    packetProcessor.AppendToPayload(connectionData.SendBuffer.Data + total - pending, nbytes);
                    pending -= nbytes;
                }

                // Move any data that remains pending to the beginning of the buffer for the next iteration
                if (pending > 0)
                    UnsafeUtility.MemMove(connectionData.SendBuffer.Data, connectionData.SendBuffer.Data + total - pending, pending);

                connectionData.SendBuffer.Length = pending;
                ctx.WebSocket.ConnectionMap[connectionId] = connectionData;
            }
        }

        // Close and clear data from disconnecting underlying connections.
        private static void ProcessUnderlyingDisconnections(ref NetworkLayerContext ctx)
        {
            var newDisconnections = ctx.WebSocket.UnderlyingConnections.GetNewDisconnections(Allocator.Temp);
            var count = newDisconnections.Length;
            for (int i = 0; i < count; i++)
            {
                var disconnection = newDisconnections[i];
                var underlyingConnectionId = disconnection.Connection;
                var connectionId = ctx.WebSocket.UnderlyingConnectionMap[underlyingConnectionId];
                if (ctx.WebSocket.Connections.ConnectionAt(connectionId.Id) == connectionId)
                {
                    // We only want to initiate and finish the disconnection if we're not
                    // already disconnecting, since that would indicate that the disconnection
                    // is coming from the layer below. If we are already disconnecting then it
                    // means we (or a layer above) initiated the disconnection and this will be
                    // handled elsewhere.
                    var state = ctx.WebSocket.Connections.GetConnectionState(connectionId);
                    if (state != NetworkConnection.State.Disconnecting && state != NetworkConnection.State.Disconnected)
                    {
                        ctx.WebSocket.Connections.StartDisconnecting(ref connectionId, disconnection.Reason);
                        ctx.WebSocket.Connections.FinishDisconnecting(ref connectionId);
                    }
                }
            }
        }

        // Process WebSocket State changes for each connection. WebSocket State transitions happen in
        // combination with the current connection state (from the main connection list).
        private static void ProcessConnectionStates(ref NetworkLayerContext ctx)
        {
            var rand = new Mathematics.Random((uint)TimerHelpers.GetTicks());
            var count = ctx.WebSocket.Connections.Count;
            for (int i = 0; i < count; i++)
            {
                var connectionId = ctx.WebSocket.Connections.ConnectionAt(i);
                var connectionState = ctx.WebSocket.Connections.GetConnectionState(connectionId);
                var networkConfig = ctx.Settings.GetNetworkConfigParameters();
                switch (connectionState)
                {
                    case NetworkConnection.State.Disconnecting:
                    {
                        var connectionData = ctx.WebSocket.ConnectionMap[connectionId];
                        switch (connectionData.WebSocketState)
                        {
                            case WebSocket.State.ClosedAndFlushed:
                                break;
                            // If the WebSocket is closed, wait until the send buffer is flushed to the
                            // underlying layer.
                            case WebSocket.State.Closed:
                                if (connectionData.SendBuffer.Length == 0)
                                    connectionData.WebSocketState = WebSocket.State.ClosedAndFlushed;
                                break;
                            // If a WebSocket CLOSE has been sent, check for the close timeout waiting for a
                            // reply. A WebSocket CLOSE reply is expected in the receive queue and no other
                            // packet will be sent after the send buffer is flushed. If the remote peer does
                            // not close the connection within the time limit we can force it.
                            case WebSocket.State.Closing:
                                if (ctx.Time - connectionData.CloseTimeStamp > networkConfig.disconnectTimeoutMS)
                                {
                                    // Nothing in the send buffer is relevant anymore because a timeout is final.
                                    connectionData.WebSocketState = WebSocket.State.ClosedAndFlushed;
                                }
                                break;
                            // If we were still in the middle of the handshake, the upper layer must want to
                            // abort the connection, so we can just force a disconnection.
                            case WebSocket.State.Opening:
                                // Nothing in the send buffer is relevant anymore because an abort is final.
                                connectionData.WebSocketState = WebSocket.State.ClosedAndFlushed;
                                break;
                            // If the upper layer is trying to disconnect normally, send a WebSocket Close and
                            // wait for a CLOSE reply. If the send buffer is full and we cannot send a CLOSE
                            // now ignore. In the next scheduled received we can try again and the send queue
                            // will eventually free up for the send buffer to flush and make room for the close.
                            // This is safe as no user data can be sent by this connection since it's not
                            // NetworkConnection.State.Connected anymore.
                            case WebSocket.State.Open:
                                if (WebSocket.Close(ref connectionData.SendBuffer, WebSocket.StatusCode.Normal, connectionData.IsClient, rand.NextUInt()))
                                {
                                    connectionData.WebSocketState = WebSocket.State.Closing;
                                    connectionData.CloseTimeStamp = ctx.Time;
                                }
                                break;
                        }

                        // If the WebSocket connection is closed-and-flushed we can close the underlying
                        // connection and discard all the connection data. Note that this may take multiple
                        // schedules as the layer below is not required to disconnect immediately.
                        if (connectionData.WebSocketState == WebSocket.State.ClosedAndFlushed)
                        {
                            ConnectionListUtility.Disconnect(ref ctx.WebSocket.UnderlyingConnections, ref connectionData.UnderlyingConnectionId);
                            ctx.WebSocket.Connections.FinishDisconnecting(ref connectionId);
                        }

                        ctx.WebSocket.ConnectionMap[connectionId] = connectionData;
                    }
                    break;
                    case NetworkConnection.State.Connecting:
                    {
                        var connectionData = ctx.WebSocket.ConnectionMap[connectionId];

                        switch (connectionData.WebSocketState)
                        {
                            // If this is a brand new CLIENT connection from which we have to send an
                            // HTTP UPGARDE try to complete an underlying connection and initialize the
                            // connection data.
                            case WebSocket.State.None:
                            {
                                var remoteEndpoint = ctx.WebSocket.Connections.GetConnectionEndpoint(connectionId);
                                if (!ConnectionListUtility.TryConnect(ref ctx.WebSocket.UnderlyingConnections, ref remoteEndpoint, ref connectionData.UnderlyingConnectionId))
                                {
                                    ctx.WebSocket.ConnectionMap[connectionId] = connectionData;
                                    if (connectionData.UnderlyingConnectionId.IsCreated)
                                        ctx.WebSocket.UnderlyingConnectionMap[connectionData.UnderlyingConnectionId] = connectionId;

                                    continue;
                                }

                                connectionData.WebSocketState = WebSocket.State.Opening;
                                connectionData.Role = WebSocket.Role.Client;
                                connectionData.Keys.Key[0] = rand.NextUInt();
                                connectionData.Keys.Key[1] = rand.NextUInt();
                                connectionData.Keys.Key[2] = rand.NextUInt();
                                connectionData.Keys.Key[3] = rand.NextUInt();
                                connectionData.CreateTimeStamp = ctx.Time;

                                var path = ctx.Settings.GetWebSocketParameters().Path;
                                WebSocket.Connect(ref connectionData.SendBuffer, ref remoteEndpoint, ref connectionData.Keys, ref path);
                            }
                            break;
                            // If this is a active (client) connection for which an HTTP UPGARDE has already
                            // been sent and we're waiting for an HTTP SWITCHING PROTOCOL; or this is a
                            // passive (server) connection from which we're waiting for a complete (and valid)
                            // HTTP UPGRADE, check the connection timeout.
                            case WebSocket.State.Opening:
                                if (ctx.Time - connectionData.CreateTimeStamp >  networkConfig.connectTimeoutMS)
                                {
                                    // Nothing in the send buffer is releavent anymore because a timeout is final.
                                    ctx.WebSocket.Connections.StartDisconnecting(ref connectionId, Error.DisconnectReason.MaxConnectionAttempts);
                                    connectionData.WebSocketState = WebSocket.State.ClosedAndFlushed;
                                }
                                break;
                            default:
                                Warn($"Invalid connection state: {connectionState}, {connectionData.WebSocketState}");
                                break;
                        }
                        ctx.WebSocket.ConnectionMap[connectionId] = connectionData;
                    }
                    break;
                    case NetworkConnection.State.Connected:
                    {
                        var connectionData = ctx.WebSocket.ConnectionMap[connectionId];
                        if (connectionData.WebSocketState == WebSocket.State.Open)
                        {
                            if (networkConfig.heartbeatTimeoutMS > 0 && !connectionData.IsWaitingForPong &&
                                ctx.Time - connectionData.ReceiveTimeStamp > networkConfig.heartbeatTimeoutMS)
                            {
                                // If there is not enough space in the send buffer we can try again in the
                                // next schedule, this is not a critial error.
                                if (WebSocket.Ping(ref connectionData.SendBuffer, connectionData.IsClient, rand.NextUInt()))
                                {
                                    connectionData.IsWaitingForPong = true;
                                }
                            }
                        }
                        else
                        {
                            Warn($"Invalid connection state: {connectionState}, {connectionData.WebSocketState}");
                        }
                        ctx.WebSocket.ConnectionMap[connectionId] = connectionData;
                    }
                    break;
                    case NetworkConnection.State.Disconnected:
                        // Do nothing. This is not a default fallback clause so the compiler can generate a warning
                        // if someone one day defines a new connection state and forgets to handle it here.
                        break;
                }
            }
        }

        // Process all data messages. All packets pass through the RecvBuffer to be segmented into
        // individual HTTP handshake messages or WebSocket frames.
        private static void ProcessReceivedMessages(ref NetworkLayerContext ctx, ref PacketsQueue queue)
        {
            var rand = new Mathematics.Random((uint)TimerHelpers.GetTicks());
            var count = queue.Count;
            for (int i = 0; i < count; i++)
            {
                var packetProcessor = queue[i];

                // Must check packets up to ReceiveQueue.PayloadCapacity here (including WebSocket.MaxHeaderSize)
                // because in theory, a handshake packet larger than MTU would be split by the layer below (or
                // network interface) into potentially multiple MTU-sized segments with no header.
                if (packetProcessor.Length == 0 || packetProcessor.Length > queue.PayloadCapacity)
                {
                    packetProcessor.Drop();
                    continue;
                }

                var underlyingConnectionId = packetProcessor.ConnectionRef;
                var connectionId = ctx.WebSocket.UnderlyingConnectionMap[underlyingConnectionId];

                // If this is a packet from an untracked connection it might be a new  HTTP UPGRADE (complete or
                // incomplete), so start a new connection to decode whatever it is. This is assuming the underlying
                // layer would never let a packet pass for a connection that is not fully connected in that level.
                if (!connectionId.IsCreated)
                {
                    connectionId = ctx.WebSocket.Connections.StartConnecting(ref packetProcessor.EndpointRef);
                    ctx.WebSocket.ConnectionMap[connectionId] = new ConnectionData
                    {
                        UnderlyingConnectionId = underlyingConnectionId,

                        // Different than active (client) connections, passive (server) connections do not require
                        // WebSocket.Keys to be initialized.
                        WebSocketState = WebSocket.State.Opening,
                        Role = WebSocket.Role.Server,
                        CreateTimeStamp = ctx.Time
                    };

                    ctx.WebSocket.UnderlyingConnectionMap[underlyingConnectionId] = connectionId;
                }

                // If the connection is not disconnected and the WebSocket is not closed yet, process the received
                // packet.
                var connectionState = ctx.WebSocket.Connections.GetConnectionState(connectionId);
                if (connectionState != NetworkConnection.State.Disconnected)
                {
                    var connectionData = ctx.WebSocket.ConnectionMap[connectionId];
                    if (connectionData.WebSocketState != WebSocket.State.Closed
                        && connectionData.WebSocketState != WebSocket.State.ClosedAndFlushed)
                    {
                        var available = connectionData.RecvBuffer.Available;
                        if (packetProcessor.Length <= available)
                        {
                            // Copy packet data into the receive buffer.
                            packetProcessor.CopyPayload(connectionData.RecvBuffer.Data + connectionData.RecvBuffer.Length, packetProcessor.Length);
                            connectionData.RecvBuffer.Length += packetProcessor.Length;

                            // If handshake is incomplete, try to complete.
                            if (connectionData.WebSocketState == WebSocket.State.Opening)
                            {
                                // WebSocket.Handshake returns WebSocket.State.Opening (incomplete),
                                // WebSocket.State.Open (complete) or WebSocket.State.Closed (error).
                                // If an error occurs, an error message may get written into the send buffer to
                                // be transmitted by the next send job scheduled.
                                var path = ctx.Settings.GetWebSocketParameters().Path;
                                connectionData.WebSocketState = WebSocket.Handshake(ref connectionData.RecvBuffer,
                                    ref connectionData.SendBuffer, connectionData.IsClient, ref connectionData.Keys, ref path);

                                if (connectionData.WebSocketState == WebSocket.State.Closed)
                                {
                                    ctx.WebSocket.Connections.StartDisconnecting(ref connectionId, Error.DisconnectReason.ProtocolError);
                                }
                                else if (connectionData.WebSocketState == WebSocket.State.Open)
                                {
                                    connectionData.ReceiveTimeStamp = ctx.Time;
                                    if (connectionData.IsClient)
                                        ctx.WebSocket.Connections.FinishConnectingFromLocal(ref connectionId);
                                    else
                                        ctx.WebSocket.Connections.FinishConnectingFromRemote(ref connectionId);
                                }
                            }

                            // If handshake is complete, we can receive PING/PONG/DATA/CLOSE or a CLOSE reply.
                            if (connectionData.WebSocketState == WebSocket.State.Open || connectionData.WebSocketState == WebSocket.State.Closing)
                                ProcessWebSocketFrames(ref ctx, ref queue, ref rand, ref connectionId, ref connectionData);
                        }
                        else
                        {
                            // If we hit this it means we've left data accumulate in the receive
                            // buffer without being able to enqueue its packets on the receive
                            // queue and now we don't have any space left. The only things we
                            // can do is abort and tell the user what they can do to avoid this
                            // problem in the future.
                            Warn("Insufficient space in receive queue, consider increasing receiveQueueCapacity.");
                            ctx.WebSocket.Connections.StartDisconnecting(ref connectionId, Error.DisconnectReason.ProtocolError);
                            connectionData.WebSocketState = WebSocket.State.Closed;
                        }
                    }
                    ctx.WebSocket.ConnectionMap[connectionId] = connectionData;
                }

                // Packet is always dropped because websocket messages must be processed by ProcessWebSocketFrames (eg. can be fragmented)
                // and the upper layer should only see the content of connectionData.RecvBuffer when the message is valid and complete.
                packetProcessor.Drop();
            }
        }

        // Process all websocket frames in the recv buffer. Only happens after the hadnshake is complete.
        private static void ProcessWebSocketFrames(ref NetworkLayerContext ctx, ref PacketsQueue queue, ref Mathematics.Random rand, ref ConnectionId connectionId, ref ConnectionData connectionData)
        {
            var total = connectionData.RecvBuffer.Length;
            if (total <= 0)
                return;

            var maxPayloadSize = queue.PayloadCapacity - WebSocket.MaxHeaderSize;

            var pending = total;
            fixed(byte* start = connectionData.RecvBuffer.Data)
            {
                byte* end = start + total;
                byte* data = start;

                while (data < end)
                {
                    // Yield if minimum header has not beend received yet
                    if (end - data < 2)
                        break;

                    // Calculate the header size
                    var headerSize = 2;
                    var payloadByte = data[1] & 0x7f;
                    if ((data[1] & 0x80) != 0)
                        headerSize += 4;
                    if (payloadByte == 126)
                        headerSize += 2;
                    else if (payloadByte == 127)
                        headerSize += 8;

                    // Yield if complete header has not beend received yet
                    if (end - data < headerSize)
                        break;

                    var isClient = connectionData.IsClient;
                    var isFragment = (data[0] & 0x80) == 0;
                    var opcode = data[0] & 0x0F;
                    var masked = (data[1] & 0x80) != 0;

                    // Receiving a message with invalid header bits or a masked message on the client or an
                    // unmasked message on the server are all protocol errors.
                    var invalidHeaderBits = (data[0] & 0x70) != 0;
                    var invalidMasking = masked == isClient;
                    var invalidFragmentation = isFragment && opcode != (int)WebSocket.Opcode.Continuation && opcode != (int)WebSocket.Opcode.BinaryData;

                    if (invalidHeaderBits || invalidMasking || invalidFragmentation)
                    {
                        WarnIf(invalidHeaderBits, "Received message with invalid reserved header bits");
                        WarnIf(invalidMasking, "Received message with unexpected masking");
                        WarnIf(invalidFragmentation, "Received a fragmented control frame.");

                        Abort(ref ctx, ref rand, ref connectionId, ref connectionData, WebSocket.StatusCode.ProtocolError, isClient);
                        return;
                    }

                    // A complete header is available so figure out how big the payload is.
                    var wsPayloadSize = 0UL;
                    if (payloadByte == 127)
                    {
                        wsPayloadSize = ((ulong)data[2] << 56) + ((ulong)data[3] << 48) +
                            ((ulong)data[4] << 40) + ((ulong)data[5] << 32) +
                            ((ulong)data[6] << 24) + ((ulong)data[7] << 16) +
                            ((ulong)data[8] << 8)  +  (ulong)data[9];
                    }
                    else if (payloadByte == 126)
                    {
                        wsPayloadSize = ((ulong)data[2] << 8) + data[3];
                    }
                    else
                    {
                        wsPayloadSize = (ulong)payloadByte;
                    }

                    // We don't support payloads larger than maxPayloadSize.
                    if (wsPayloadSize > (ulong)maxPayloadSize)
                    {
                        Warn($"Received a message with a payload size of {wsPayloadSize} which exceeds maximum of {maxPayloadSize} supported");
                        Abort(ref ctx, ref rand, ref connectionId, ref connectionData, WebSocket.StatusCode.MessageTooBig, isClient);
                        return;
                    }

                    var payloadSize = (int)wsPayloadSize;

                    // Update pointer to start of payload
                    data += headerSize;

                    // Yield if complete payload has not been received yet
                    if (end - data < payloadSize)
                        break;

                    // Unmask the payload
                    if (masked)
                        ApplyMask(data, payloadSize);

                    if (opcode == (int)WebSocket.Opcode.Continuation)
                    {
                        var invalidFragment = !connectionData.IsReceivingPayload;
                        var invalidTotalSize = (connectionData.RecvPayload.Length + payloadSize) > maxPayloadSize;
                        if (invalidFragment || invalidTotalSize)
                        {
                            WarnIf(invalidFragment, "Received a continuation that doesn't belong to a message");
                            WarnIf(invalidTotalSize, $"Total message size is larger than maximum of {maxPayloadSize} supported");

                            var status = invalidFragment ? WebSocket.StatusCode.ProtocolError : WebSocket.StatusCode.MessageTooBig;
                            Abort(ref ctx, ref rand, ref connectionId, ref connectionData, status, isClient);
                            return;
                        }

                        if (payloadSize > 0)
                        {
                            fixed(byte* recvPayload = connectionData.RecvPayload.Data)
                            {
                                UnsafeUtility.MemCpy(recvPayload + connectionData.RecvPayload.Length, data, payloadSize);
                                connectionData.RecvPayload.Length += payloadSize;

                                // If this is the last fragment we can push the message
                                if (!isFragment)
                                {
                                    if (!queue.EnqueuePacket(out var packetProcessor))
                                    {
                                        // Leave the frame there and hope we can process it later. Undo what
                                        // we did so that it can be processed again from scratch.
                                        connectionData.RecvPayload.Length -= payloadSize;
                                        if (masked)
                                            ApplyMask(data, payloadSize);
                                        break;
                                    }

                                    packetProcessor.ConnectionRef = connectionId;
                                    packetProcessor.EndpointRef = ctx.WebSocket.Connections.GetConnectionEndpoint(connectionId);
                                    packetProcessor.AppendToPayload(recvPayload, connectionData.RecvPayload.Length);

                                    connectionData.RecvPayload.Length = 0;
                                    connectionData.IsReceivingPayload = false;
                                }
                            }
                        }
                    }
                    else if (opcode == (int)WebSocket.Opcode.TextData)
                    {
                        Abort(ref ctx, ref rand, ref connectionId, ref connectionData, WebSocket.StatusCode.UnsupportedDataType, isClient);
                        return;
                    }
                    else if (opcode == (int)WebSocket.Opcode.BinaryData)
                    {
                        if (payloadSize > 0)
                        {
                            if (connectionData.IsReceivingPayload)
                            {
                                Warn("Received a new data message before the previous fragmented message was complete");
                                Abort(ref ctx, ref rand, ref connectionId, ref connectionData, WebSocket.StatusCode.ProtocolError, isClient);
                                return;
                            }

                            // If this is a fragment store in the RecvPayload
                            if (isFragment)
                            {
                                fixed(byte* payload = connectionData.RecvPayload.Data)
                                {
                                    UnsafeUtility.MemCpy(payload, data, payloadSize);
                                    connectionData.RecvPayload.Length = payloadSize;
                                    connectionData.IsReceivingPayload = true;
                                }
                            }
                            // If this is a complete message, push into the receive queue
                            else
                            {
                                if (!queue.EnqueuePacket(out var packetProcessor))
                                {
                                    // Leave the frame there and hope we can process it later. Undo the
                                    // unmasking so that it can be processed again from scratch.
                                    if (masked)
                                        ApplyMask(data, payloadSize);
                                    break;
                                }

                                packetProcessor.ConnectionRef = connectionId;
                                packetProcessor.EndpointRef = ctx.WebSocket.Connections.GetConnectionEndpoint(connectionId);
                                packetProcessor.AppendToPayload(data, payloadSize);
                            }
                        }
                    }
                    else if (opcode == (int)WebSocket.Opcode.Close)
                    {
                        if (connectionData.WebSocketState == WebSocket.State.Closing)
                        {
                            connectionData.WebSocketState = WebSocket.State.ClosedAndFlushed;
                            ConnectionListUtility.Disconnect(ref ctx.WebSocket.UnderlyingConnections, ref connectionData.UnderlyingConnectionId);
                            ctx.WebSocket.Connections.FinishDisconnecting(ref connectionId);
                        }
                        else
                        {
                            var status = payloadSize > 1 ? (WebSocket.StatusCode)((data[0] << 8) + data[1]) : WebSocket.StatusCode.Normal;
                            Abort(ref ctx, ref rand, ref connectionId, ref connectionData, status, isClient);
                        }
                        return;
                    }
                    else if (opcode == (int)WebSocket.Opcode.Ping)
                    {
                        if (connectionData.WebSocketState != WebSocket.State.Closing)
                        {
                            if (!WebSocket.Pong(ref connectionData.SendBuffer, data, payloadSize, isClient, rand.NextUInt()))
                            {
                                Warn("Insufficient send buffer.");
                                Abort(ref ctx, ref rand, ref connectionId, ref connectionData, WebSocket.StatusCode.InternalError, isClient);
                                return;
                            }
                        }
                    }
                    else if (opcode == (int)WebSocket.Opcode.Pong)
                    {
                        connectionData.IsWaitingForPong = false;
                    }
                    else
                    {
                        Warn($"Received message with an unsupported opcode: 0x{opcode:X2}");
                        Abort(ref ctx, ref rand, ref connectionId, ref connectionData, WebSocket.StatusCode.ProtocolError, isClient);
                        return;
                    }

                    data += payloadSize;
                    pending -= headerSize;
                    pending -= payloadSize;

                    // Save the time of the latest frame received
                    connectionData.ReceiveTimeStamp = ctx.Time;
                }

                if (pending > 0 && pending != total)
                    UnsafeUtility.MemMove(start, start + total - pending, pending);
            }
            connectionData.RecvBuffer.Length = pending;
        }

        // Applies the masking key (located right before the payload) to the payload. Since this is a XOR, calling
        // it a second time on the same data reverts it.
        private static void ApplyMask(byte* data, int payloadSize)
        {
            var maskBytes = data - 4;
            for (int i = 0; i < payloadSize; ++i)
                data[i] = (byte)(data[i] ^ maskBytes[i & 3]);
        }

        private static void Abort(ref NetworkLayerContext ctx, ref Mathematics.Random rand, ref ConnectionId connectionId, ref ConnectionData connectionData, WebSocket.StatusCode status, bool isClient)
        {
            if (connectionData.WebSocketState != WebSocket.State.Closing)
            {
                WebSocket.Close(ref connectionData.SendBuffer, status, isClient, rand.NextUInt());
            }

            var state = ctx.WebSocket.Connections.GetConnectionState(connectionId);
            if (state != NetworkConnection.State.Disconnected && state != NetworkConnection.State.Disconnecting)
                ctx.WebSocket.Connections.StartDisconnecting(ref connectionId, Error.DisconnectReason.ProtocolError);
            connectionData.WebSocketState = WebSocket.State.Closed;
        }

    }

#pragma warning disable CS0282
    internal partial struct NetworkLayerContext
    {
        // Layer is optional so this may not be initialized.
        [NativeDisableContainerSafetyRestriction]
        internal WebSocketLayer.WebSocketLayerContext WebSocket;
    }
#pragma warning restore CS0282
}
#endif
