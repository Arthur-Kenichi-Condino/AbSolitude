using Unity.Burst;
using Unity.Collections;
using Unity.Networking.Transport.Analytics;
using Unity.Networking.Transport.Utilities;

namespace Unity.Networking.Transport
{
    [BurstCompile]
    internal struct AnalyticsLayer : INetworkLayer
    {
        internal struct AnalyticsContext
        {
            public PacketSizeStatistics PacketSizes;
            public RunningStatistics QueueUsage;
            public ulong TotalBytes;
            public ulong TotalPackets;
            public int OSHeaderOverhead;
        }

        internal struct AnalyticsLayerContext
        {
            public NativeReference<AnalyticsContext> RxContext;
            public NativeReference<AnalyticsContext> TxContext;
            public BandwidthMonitor RxBandwidthMonitor;
            public BandwidthMonitor TxBandwidthMonitor;
        }

        public void Initialize(ref ConnectionList connections, ref NetworkLayerContext ctx, ref int padding, out NetworkLayerOperations operations)
        {
            operations = new NetworkLayerOperations
            {
                Dispose = BurstCompiler.CompileFunctionPointer<NetworkLayerOperations.DisposeDelegate>(Dispose),
                Receive = BurstCompiler.CompileFunctionPointer<NetworkLayerOperations.ReceiveDelegate>(Receive),
                Send = BurstCompiler.CompileFunctionPointer<NetworkLayerOperations.SendDelegate>(Send),
            };

            ctx.Analytics.RxContext = new NativeReference<AnalyticsContext>(Allocator.Persistent);
            ctx.Analytics.TxContext = new NativeReference<AnalyticsContext>(Allocator.Persistent);

            var fixedFrameTime = ctx.Settings.GetNetworkConfigParameters().fixedFrameTimeMS;
            var now = fixedFrameTime > 0 ? 1 : TimerHelpers.GetCurrentTimestampMS();

            ctx.Analytics.RxBandwidthMonitor = new BandwidthMonitor(now, Allocator.Persistent);
            ctx.Analytics.TxBandwidthMonitor = new BandwidthMonitor(now, Allocator.Persistent);
        }

        [BurstCompile(DisableDirectCall = true)]
        [AOT.MonoPInvokeCallback(typeof(NetworkLayerOperations.DisposeDelegate))]
        private static void Dispose(ref NetworkLayerContext ctx)
        {
            ctx.Analytics.RxContext.Dispose();
            ctx.Analytics.TxContext.Dispose();
            ctx.Analytics.RxBandwidthMonitor.Dispose();
            ctx.Analytics.TxBandwidthMonitor.Dispose();
        }

        [BurstCompile(DisableDirectCall = true)]
        [AOT.MonoPInvokeCallback(typeof(NetworkLayerOperations.ReceiveDelegate))]
        private static void Receive(ref NetworkLayerContext ctx, ref PacketsQueue queue)
        {
            ProcessQueue(ref ctx, queue, ref ctx.Analytics.RxContext, ref ctx.Analytics.RxBandwidthMonitor);
        }

        [BurstCompile(DisableDirectCall = true)]
        [AOT.MonoPInvokeCallback(typeof(NetworkLayerOperations.SendDelegate))]
        private static void Send(ref NetworkLayerContext ctx, ref PacketsQueue queue)
        {
            ProcessQueue(ref ctx, queue, ref ctx.Analytics.TxContext, ref ctx.Analytics.TxBandwidthMonitor);
        }

        private static void ProcessQueue(ref NetworkLayerContext ctx, PacketsQueue queue, ref NativeReference<AnalyticsContext> contextRef, ref BandwidthMonitor bandwidthMonitor)
        {
            var analyticsCtx = contextRef.Value;

            var bytes = 0;
            var packets = 0;

            var count = queue.Count;
            for (int i = 0; i < count; ++i)
            {
                var packetProcessor = queue[i];
                if (packetProcessor.Length == 0)
                    continue;

                var packetSize = packetProcessor.Length + analyticsCtx.OSHeaderOverhead;
#if UNITY_WEBGL && !UNITY_EDITOR
                // WebSocket header needs 2 extra bytes if the payload is larger than 125 bytes
                // (Note that we presume WebSocket is in use here. It could technically be IPC,
                // but that's not a common use case for WebGL. Worst case we just uselessly add
                // 2 bytes of overhead to some packets.)
                if (packetProcessor.Length > 125)
                    packetSize += 2;
#endif
                analyticsCtx.PacketSizes.AddPacket((uint)packetSize);
                bytes += packetSize;
                packets++;
            }

            bandwidthMonitor.AddSample(ctx.Time, (ulong)bytes);

            analyticsCtx.QueueUsage.AddDataPoint((uint)count);
            analyticsCtx.TotalBytes += (ulong)bytes;
            analyticsCtx.TotalPackets += (ulong)packets;

            contextRef.Value = analyticsCtx;
        }
    }

#pragma warning disable CS0282
    internal partial struct NetworkLayerContext
    {
        internal AnalyticsLayer.AnalyticsLayerContext Analytics;
    }
#pragma warning restore CS0282
}
