using System;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Networking.Transport.Relay;
using Unity.Networking.Transport.TLS;
using UnityEngine;

namespace Unity.Networking.Transport
{
    internal unsafe struct NetworkStack : IDisposable
    {
        private NetworkLayerContext m_Context;

        private NativeList<NetworkLayerOperations> m_LayerOperations;
        private NativeList<int> m_AccumulatedPacketPadding;

#pragma warning disable CS9084
        /// <summary>Reference to context used for all network layers.</summary>
        public ref NetworkLayerContext Context => ref m_Context;
#pragma warning restore CS9084

        /// <summary>Connection list at the top-most layer.</summary>
        public ConnectionList Connections => m_Context.SimpleConnection.Connections;

        /// <summary>Network settings used by the network stack.</summary>
        public NetworkSettings Settings => m_Context.Settings;

        /// <summary>
        /// Total packet padding for all layers in the stack, with an extra byte added to account
        /// for the pipeline ID (even though that's not actually handled by the network stack).
        /// </summary>
        public int PacketPadding => 1 + (m_AccumulatedPacketPadding.Length > 0
            ? m_AccumulatedPacketPadding[m_AccumulatedPacketPadding.Length - 1]
            : 0);

        /// <summary>
        /// Initialize a new network stack for the given settings and network interface. This also
        /// allocates the receive and send queues since that can be tied to the initialization of
        /// the network interface.
        /// </summary>
        /// <typeparam name="N">Type of the network interface.</typeparam>
        /// <param name="stack">Initialized network stack.</param>
        /// <param name="networkInterface">Network interface to use.</param>
        /// <param name="settings">Network settings to apply.</param>
        /// <param name="sendQueue">Queue for outgoing packets.</param>
        /// <param name="receiveQueue">Queue for incoming packets.</param>
        public static void Initialize<N>(
            out NetworkStack stack,
            ref N networkInterface,
            NetworkSettings settings,
            out PacketsQueue receiveQueue,
            out PacketsQueue sendQueue) where N : INetworkInterface
        {
            stack = default;
            receiveQueue = default;
            sendQueue = default;

            var persistentSettings = new NetworkSettings(settings, Allocator.Persistent);
            stack.m_Context = new NetworkLayerContext { Settings = persistentSettings };

            stack.m_LayerOperations = new NativeList<NetworkLayerOperations>(8, Allocator.Persistent);
            stack.m_AccumulatedPacketPadding = new NativeList<int>(8, Allocator.Persistent);
            stack.m_Context.ReceiveResult = new OperationResult("receive", Allocator.Persistent);

            var currentConnections = default(ConnectionList);

            try
            {
                stack.AddInterfaceLayer(ref networkInterface, ref currentConnections, out receiveQueue, out sendQueue);

                // We always want analytics right above the network interface layer as that's where
                // we'll have the most low-level information we can get about the traffic.
                stack.AddLayer(new AnalyticsLayer(), ref currentConnections);

                var isRelay = settings.TryGet<RelayNetworkParameter>(out _);
                var isSecure = isRelay
                    ? settings.GetRelayParameters().ServerData.IsSecure == 1
                    : settings.TryGet<SecureNetworkProtocolParameter>(out _);

#if !UNITY_WEBGL || UNITY_EDITOR
                // If we're using WebSockets then we need to add the TLS and WebSocket layers before
                // the simulator since those layers work on the assumption of a reliable stream of
                // packets, which the simulator layer can break if it drops or re-orders packets.
                if (networkInterface is WebSocketNetworkInterface)
                {
                    if (isSecure) stack.AddLayer(new TLSLayer(), ref currentConnections);
                    stack.AddLayer(new WebSocketLayer(), ref currentConnections);
                }
#endif

                // Barring the WebSocket considerations noted above, simulator layer should always
                // be as low as possible in the stack so it can impact as much traffic as possible.
                stack.AddLayer(new SimulatorLayer(), ref currentConnections);

#if !UNITY_WEBGL || UNITY_EDITOR
                // Allowing DTLS on any non-WebSocket interface allows us to support encryption even
                // on custom network interfaces. Can only do that for non-WebGL platforms however.
                if (isSecure && !(networkInterface is WebSocketNetworkInterface))
                    stack.AddLayer(new DTLSLayer(), ref currentConnections);
#endif

                if (isRelay)
                    stack.AddLayer(new RelayLayer(), ref currentConnections);

                stack.AddLayer(new SimpleConnectionLayer(), ref currentConnections);
                stack.AddLayer(new SequenceReorderingLayer(), ref currentConnections);
            }
            catch
            {
                // Layers can throw exceptions during initialization. It's fine to bubble up the
                // exception, but we can't leave the stack half-initialized or we'll leak memory.
                // The Dispose method is designed to be safe to call even if the stack failed to
                // initialize partway through the layers.
                stack.Dispose();
                throw;
            }

            // TODO Check that currentConnections is same as SimpleConnectionLayer's.
        }

        public void Dispose()
        {
            for (int i = 0; i < m_LayerOperations.Length; i++)
            {
                m_LayerOperations[i].Dispose.Invoke(ref m_Context);
            }

            m_Context.ReceiveResult.Dispose();
            m_Context.Settings.Dispose();
            m_LayerOperations.Dispose();
            m_AccumulatedPacketPadding.Dispose();
        }

        internal void AddLayer<T>(T layer, ref ConnectionList connections) where T : unmanaged, INetworkLayer
        {
            var oldTotalPadding = PacketPadding - 1;
            var newTotalPadding = oldTotalPadding;
            var operations = default(NetworkLayerOperations);

            try
            {
                layer.Initialize(ref connections, ref m_Context, ref newTotalPadding, out operations);
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to initialize the network stack. Skipping {typeof(T)} as it threw an exception: {e}");
                return;
            }

            CheckPaddingDifference(oldTotalPadding, newTotalPadding);
            m_LayerOperations.Add(operations);
            m_AccumulatedPacketPadding.Add(newTotalPadding);
        }

        internal void AddInterfaceLayer<N>(
            ref N networkInterface,
            ref ConnectionList connections,
            out PacketsQueue receiveQueue,
            out PacketsQueue sendQueue) where N : INetworkInterface
        {
            var oldTotalPadding = PacketPadding - 1;
            var newTotalPadding = oldTotalPadding;
            var result = networkInterface.Initialize(ref m_Context.Settings, ref newTotalPadding);
            if (result != 0)
            {
                Debug.LogError($"Failed to initialize the network interface {typeof(N)} with error code: {result}.");
                receiveQueue = default;
                sendQueue = default;
                return;
            }

            CheckPaddingDifference(oldTotalPadding, newTotalPadding);

            // NetworkInterfaceLayer is just a dummy layer that we add there just so that there's
            // always something for the network interface in this spot in the layer lists.
            var layer = new NetworkInterfaceLayer();
            layer.Initialize(ref connections, ref m_Context, ref newTotalPadding, out var operations);

            m_LayerOperations.Add(operations);
            m_AccumulatedPacketPadding.Add(newTotalPadding);

            // If the network interface provides a connection list, create it now.
            if (networkInterface is IConnectionListProvider provider)
            {
                var list = provider.CreateConnectionList();
                if (list.IsCreated)
                {
                    connections = list;
                    networkInterface = (N)provider;
                }
            }

            // Create the receive/send packet queues.
            var networkConfig = m_Context.Settings.GetNetworkConfigParameters();
            var receiveQueueCapacity = networkConfig.receiveQueueCapacity;
            var sendQueueCapacity = networkConfig.sendQueueCapacity;
            var payloadSize = networkConfig.maxMessageSize;

#if !UNITY_WEBGL || UNITY_EDITOR
            if (networkInterface is UDPNetworkInterface udpInterface)
            {
                udpInterface.CreateQueues(sendQueueCapacity, receiveQueueCapacity, payloadSize, out sendQueue, out receiveQueue);
                networkInterface = (N)(INetworkInterface)udpInterface;
            }
            else
#endif
            {
                receiveQueue = new PacketsQueue(receiveQueueCapacity, payloadSize);
                sendQueue = new PacketsQueue(sendQueueCapacity, payloadSize);
            }
        }

        public void RunLayerReceiveOperations(ref PacketsQueue receiveQueue)
        {
            for (int i = 0; i < m_LayerOperations.Length; i++)
                m_LayerOperations[i].Receive.Invoke(ref m_Context, ref receiveQueue);
        }

        public void RunLayerSendOperations(ref PacketsQueue sendQueue)
        {
            var originalDefaultDataOffset = sendQueue.DefaultDataOffset;

            for (int i = m_LayerOperations.Length - 1; i >= 0; i--)
            {
                sendQueue.DefaultDataOffset = m_AccumulatedPacketPadding[i];
                m_LayerOperations[i].Send.Invoke(ref m_Context, ref sendQueue);
            }

            sendQueue.DefaultDataOffset = originalDefaultDataOffset;
        }

        [System.Diagnostics.Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        private static void CheckPaddingDifference(int oldPadding, int newPadding)
        {
            if (newPadding < oldPadding)
                throw new InvalidOperationException($"Layer reduced the packet padding from {oldPadding} to {newPadding}, which is not allowed.");
        }
    }
}
