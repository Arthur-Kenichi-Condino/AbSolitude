using System;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Burst;
using Unity.Mathematics;
using Unity.Networking.Transport.Utilities;
using UnityEngine;

namespace Unity.Networking.Transport
{
    using Random = Unity.Mathematics.Random;

    [BurstCompile]
    internal unsafe struct SimulatorLayer : INetworkLayer
    {
        internal struct PendingPacket
        {
            public fixed byte Packet[NetworkParameterConstants.AbsoluteMaxMessageSize];
            public ConnectionId ConnectionId;
            public NetworkEndpoint Endpoint;
            public long PendingUntil;
            public int Length;
            public int Offset;
        }

        internal struct SimulatorLayerContext
        {
            public NativeReference<Random> RNG;
            public NativeList<PendingPacket> SendDelayedPackets;
            public int DownStreamPadding;
        }

        public void Initialize(ref ConnectionList connections, ref NetworkLayerContext ctx, ref int padding, out NetworkLayerOperations operations)
        {
            operations = new NetworkLayerOperations
            {
                Dispose = BurstCompiler.CompileFunctionPointer<NetworkLayerOperations.DisposeDelegate>(Dispose),
                Receive = BurstCompiler.CompileFunctionPointer<NetworkLayerOperations.ReceiveDelegate>(Receive),
                Send = BurstCompiler.CompileFunctionPointer<NetworkLayerOperations.SendDelegate>(Send),
            };

            ctx.Simulator.SendDelayedPackets = new NativeList<PendingPacket>(Allocator.Persistent);

            var randomSeed = ctx.Settings.TryGet<NetworkSimulatorParameter>(out var parameters) && parameters.RandomSeed != 0
                ? parameters.RandomSeed : (uint)TimerHelpers.GetTicks();
            ctx.Simulator.RNG = new NativeReference<Random>(new Random(randomSeed), Allocator.Persistent);

            ctx.Simulator.DownStreamPadding = padding;
        }

        [BurstCompile(DisableDirectCall = true)]
        [AOT.MonoPInvokeCallback(typeof(NetworkLayerOperations.DisposeDelegate))]
        private static void Dispose(ref NetworkLayerContext ctx)
        {
            ctx.Simulator.SendDelayedPackets.Dispose();
            ctx.Simulator.RNG.Dispose();
        }

        [BurstCompile(DisableDirectCall = true)]
        [AOT.MonoPInvokeCallback(typeof(NetworkLayerOperations.ReceiveDelegate))]
        private static void Receive(ref NetworkLayerContext ctx, ref PacketsQueue queue)
        {
            if (!ctx.Settings.TryGet<NetworkSimulatorParameter>(out var parameters))
                return;

            if (ShouldSkipSimulatorInReceive(ref parameters))
                return;

            var random = ctx.Simulator.RNG.Value;

            var count = queue.Count;
            for (int i = 0; i < count; i++)
            {
                var packetProcessor = queue[i];

                var shouldDropLoss = parameters.ReceivePacketLossPercent > 0.0f && random.NextFloat(100.0f) < parameters.ReceivePacketLossPercent;
                var shouldDropMtu = parameters.ReceiveMtu > 0 && packetProcessor.Length + ctx.Simulator.DownStreamPadding > (int)parameters.ReceiveMtu;
                if (shouldDropLoss || shouldDropMtu)
                {
                    packetProcessor.Drop();
                    continue;
                }
            }

            ctx.Simulator.RNG.Value = random;
        }

        [BurstCompile(DisableDirectCall = true)]
        [AOT.MonoPInvokeCallback(typeof(NetworkLayerOperations.SendDelegate))]
        private static void Send(ref NetworkLayerContext ctx, ref PacketsQueue queue)
        {
            if (!ctx.Settings.TryGet<NetworkSimulatorParameter>(out var parameters))
                return;

            if (ShouldSkipSimulatorInSend(ref parameters))
                return;

            var random = ctx.Simulator.RNG.Value;

            ProcessSendPackets(ref ctx, ref queue, ref random, ref parameters);
            EnqueuePendingPackets(ref ctx, ref queue);

            ctx.Simulator.RNG.Value = random;
        }

        private static bool ShouldSkipSimulatorInReceive(ref NetworkSimulatorParameter parameters)
        {
            return parameters.ReceivePacketLossPercent == 0.0f
                && parameters.ReceiveMtu == 0;
        }

        private static bool ShouldSkipSimulatorInSend(ref NetworkSimulatorParameter parameters)
        {
            return parameters.SendPacketLossPercent == 0.0f
                && parameters.SendDelayMS == 0
                && parameters.SendJitterMS == 0
                && parameters.SendDuplicatePercent == 0.0f;
        }

        private static void ProcessSendPackets(ref NetworkLayerContext ctx, ref PacketsQueue queue, ref Random random, ref NetworkSimulatorParameter parameters)
        {
            var count = queue.Count;
            for (int i = 0; i < count; i++)
            {
                var packetProcessor = queue[i];

                // Check if we need to drop this packet.
                if (parameters.SendPacketLossPercent > 0.0f && random.NextFloat(100.0f) < parameters.SendPacketLossPercent)
                {
                    packetProcessor.Drop();
                    continue;
                }

                // If there's no delay, jitter, or duplication, we can just stop here and avoid
                // having to deal with the expense of copying the packet to the pending list.
                if (parameters.SendDelayMS == 0 && parameters.SendJitterMS == 0 && parameters.SendDuplicatePercent == 0.0f)
                    continue;

                // Add delay and jitter. Even if there isn't any, we need to add the packets to
                // the pending list to avoid messing up the order of duplicated packets.
                var delay = parameters.SendDelayMS + math.max(0, random.NextInt(2 * (int)parameters.SendJitterMS) - (int)parameters.SendJitterMS);
                var pendingPacket = new PendingPacket
                {
                    PendingUntil = ctx.Time + delay,
                    Length = packetProcessor.Length,
                    Offset = packetProcessor.Offset,
                    ConnectionId = packetProcessor.ConnectionRef,
                    Endpoint = packetProcessor.EndpointRef,
                };
                packetProcessor.CopyPayload(pendingPacket.Packet, packetProcessor.Length);
                ctx.Simulator.SendDelayedPackets.Add(pendingPacket);

                // Check if we need to duplicate this packet.
                if (random.NextFloat(100.0f) < parameters.SendDuplicatePercent)
                {
                    // Recompute a new delay for the duplicate. We don't want duplicates to
                    // always be delivered together at the same time if there is jitter.
                    pendingPacket.PendingUntil = ctx.Time + parameters.SendDelayMS + random.NextUInt(2 * parameters.SendJitterMS) - parameters.SendJitterMS;
                    ctx.Simulator.SendDelayedPackets.Add(pendingPacket);
                }

                packetProcessor.Drop();
            }
        }

        private static void EnqueuePendingPackets(ref NetworkLayerContext ctx, ref PacketsQueue queue)
        {
            // We try to re-use packets that were dropped instead of always enqueuing new ones.
            // This variable tracks the index in Packets throughout the loop below.
            var packetsIndex = 0;
            var initialCount = queue.Count;

            // Compact in a single pass to preserve order without shifting the list on every removal.
            var pendingPackets = ctx.Simulator.SendDelayedPackets;
            var pendingPacketsPtr = (PendingPacket*)pendingPackets.GetUnsafePtr();
            var writeIndex = 0;
            var readIndex = 0;

            for (; readIndex < pendingPackets.Length; readIndex++)
            {
                var pendingPacket = pendingPacketsPtr + readIndex;

                if (ctx.Time >= pendingPacket->PendingUntil)
                {
                    var packetProcessor = default(PacketProcessor);

                    // Select a packet processor, either a free one from the list, or a new one.
                    if (packetsIndex < initialCount && queue[packetsIndex].Length == 0)
                    {
                        packetProcessor = queue[packetsIndex];
                        packetsIndex++;
                    }
                    else if (!queue.EnqueuePacket(out packetProcessor))
                    {
                        // No room in packets queue. No big deal. We'll just wait until next time.
                        break;
                    }

                    packetProcessor.EndpointRef = pendingPacket->Endpoint;
                    packetProcessor.ConnectionRef = pendingPacket->ConnectionId;
                    packetProcessor.SetUnsafeMetadata(0, pendingPacket->Offset);
                    packetProcessor.AppendToPayload(pendingPacket->Packet, pendingPacket->Length);
                    continue;
                }

                if (writeIndex != readIndex)
                    pendingPacketsPtr[writeIndex] = *pendingPacket;
                writeIndex++;
            }

            if (writeIndex == readIndex)
                return;

            // Keep the packets that weren't visited because the packets queue was full.
            var remaining = pendingPackets.Length - readIndex;
            UnsafeUtility.MemMove(pendingPacketsPtr + writeIndex, pendingPacketsPtr + readIndex, remaining * sizeof(PendingPacket));

            pendingPackets.ResizeUninitialized(writeIndex + remaining);
        }
    }

    /// <summary>Parameters for the global network simulator.</summary>
    /// <remarks>
    /// <para>
    /// These parameters are for the global network simulator, which applies to all traffic going
    /// through a <see cref="NetworkDriver" /> (including control traffic). For the parameters of
    /// <see cref="SimulatorPipelineStage" />, refer to <see cref="SimulatorUtility.Parameters" />.
    /// </para>
    /// <para>
    /// We recommend using <see cref="SimulatorPipelineStage" /> to simulate network conditions as
    /// it has more features than the global one (which is only intended for specialized use cases).
    /// </para>
    /// </remarks>
    [Serializable]
    public struct NetworkSimulatorParameter : INetworkParameter
    {
        /// <summary>Percentage of received packets to drop (0-100).</summary>
        /// <value>Packet loss percentage.</value>
        public float ReceivePacketLossPercent;

        /// <summary>Percentage of sent packets to drop (0-100).</summary>
        /// <value>Packet loss percentage.</value>
        public float SendPacketLossPercent;

        /// <summary>Fixed delay to apply to sent packets.</summary>
        /// <value>Delay in milliseconds.</value>
        public uint SendDelayMS;

        /// <summary>Delay variance to apply to sent packets.</summary>
        /// <value>Delay in milliseconds.</value>
        public uint SendJitterMS;

        /// <summary>Percentage of sent packets to duplicate (0-100).</summary>
        /// <value>Packet duplicate percentage.</value>
        public float SendDuplicatePercent;

        /// <summary>Maximum packet length to process when receiving messages.</summary>
        /// <value>Maximum size in bytes.</value>
        public float ReceiveMtu;

        internal uint RandomSeed;

        /// <inheritdoc/>
        public bool Validate()
        {
            if (ReceivePacketLossPercent < 0.0f || ReceivePacketLossPercent > 100.0f)
            {
                Debug.LogError($"{nameof(ReceivePacketLossPercent)} value ({ReceivePacketLossPercent}) must be between 0 and 100.");
                return false;
            }

            if (SendPacketLossPercent < 0.0f || SendPacketLossPercent > 100.0f)
            {
                Debug.LogError($"{nameof(SendPacketLossPercent)} value ({SendPacketLossPercent}) must be between 0 and 100.");
                return false;
            }

            if (SendDuplicatePercent < 0.0f || SendDuplicatePercent > 100.0f)
            {
                Debug.LogError($"{nameof(SendDuplicatePercent)} value ({SendDuplicatePercent}) must be between 0 and 100.");
                return false;
            }

            return true;
        }
    }

    /// <summary>Extensions for <see cref="NetworkSimulatorParameter"/>.</summary>
    public static class NetworkSimulatorParameterExtensions
    {
        /// <summary>
        /// Sets the <see cref="NetworkSimulatorParameter"/> in the settings.
        /// </summary>
        /// <param name="settings">Settings to modify.</param>
        /// <param name="receivePacketLossPercent">Percentage of received packets to drop.</param>
        /// <param name="sendPacketLossPercent">Percentage of sent packets to drop.</param>
        /// <param name="sendDelayMS">Milliseconds of delay to add to sent packets.</param>
        /// <param name="sendJitterMS">Milliseconds of delaying variance sending packet.</param>
        /// <param name="sendDuplicatePercent">Percentage of sent packets to duplicate.</param>
        /// <param name="receiveMtu">Path MTU size to simulate; messages larger than this will be dropped by the receiver.</param>
        /// <returns>Settings structure with modified values.</returns>
        public static ref NetworkSettings WithNetworkSimulatorParameters(
            ref this NetworkSettings settings,
            float receivePacketLossPercent = 0.0f,
            float sendPacketLossPercent = 0.0f,
            uint sendDelayMS = 0,
            uint sendJitterMS = 0,
            float sendDuplicatePercent = 0.0f,
            int receiveMtu = 0)
        {
            var parameters = new NetworkSimulatorParameter
            {
                ReceivePacketLossPercent = receivePacketLossPercent,
                SendPacketLossPercent = sendPacketLossPercent,
                SendDelayMS = sendDelayMS,
                SendJitterMS = sendJitterMS,
                SendDuplicatePercent = sendDuplicatePercent,
                ReceiveMtu = receiveMtu
            };

            settings.AddRawParameterStruct(ref parameters);
            return ref settings;
        }

        // TODO This ModifyNetworkSimulatorParameters() extension method is NOT a pattern we want
        //      repeated throughout the code. At some point we'll want to deprecate it and replace
        //      it with a proper general mechanism to modify settings at runtime (see MTT-4161).

        /// <summary>Modify the parameters of the global network simulator.</summary>
        /// <param name="driver">Driver to modify.</param>
        /// <param name="newParams">New parameters for the simulator.</param>
        public static void ModifyNetworkSimulatorParameters(this NetworkDriver driver, NetworkSimulatorParameter newParams)
        {
            if (!newParams.Validate())
            {
                Debug.LogError("Modified network simulator parameters are invalid and were not applied.");
            }
            else
            {
                driver.m_NetworkStack.Settings.AddRawParameterStruct(ref newParams);
            }
        }
    }

#pragma warning disable CS0282
    internal partial struct NetworkLayerContext
    {
        internal SimulatorLayer.SimulatorLayerContext Simulator;
    }
#pragma warning restore CS0282
}
