using System;
using Unity.Burst;

namespace Unity.Networking.Transport
{
    // This is a do-nothing layer that only serves as a placeholder in the list of layers when using
    // custom network interfaces that are not layers. It's easier to keep this dummy layer in the
    // list than deal with the fact that sometimes the layer list may not include the interface.
    [BurstCompile]
    internal struct NetworkInterfaceLayer : INetworkLayer
    {
        public void Initialize(ref ConnectionList connections, ref NetworkLayerContext ctx, ref int padding, out NetworkLayerOperations operations)
        {
            operations = new NetworkLayerOperations
            {
                Dispose = BurstCompiler.CompileFunctionPointer<NetworkLayerOperations.DisposeDelegate>(Dispose),
                Receive = BurstCompiler.CompileFunctionPointer<NetworkLayerOperations.ReceiveDelegate>(Receive),
                Send = BurstCompiler.CompileFunctionPointer<NetworkLayerOperations.SendDelegate>(Send),
            };
        }

        [BurstCompile(DisableDirectCall = true)]
        [AOT.MonoPInvokeCallback(typeof(NetworkLayerOperations.DisposeDelegate))]
        private static void Dispose(ref NetworkLayerContext ctx) {}

        [BurstCompile(DisableDirectCall = true)]
        [AOT.MonoPInvokeCallback(typeof(NetworkLayerOperations.ReceiveDelegate))]
        private static void Receive(ref NetworkLayerContext ctx, ref PacketsQueue queue) {}

        [BurstCompile(DisableDirectCall = true)]
        [AOT.MonoPInvokeCallback(typeof(NetworkLayerOperations.SendDelegate))]
        private static void Send(ref NetworkLayerContext ctx, ref PacketsQueue queue) {}
    }
}
