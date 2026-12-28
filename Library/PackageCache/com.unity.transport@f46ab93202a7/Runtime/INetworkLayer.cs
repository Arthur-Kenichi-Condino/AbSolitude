using System;
using System.Runtime.InteropServices;
using Unity.Burst;
using Unity.Collections;

namespace Unity.Networking.Transport
{
    internal interface INetworkLayer
    {
        /// <summary>
        /// Initialize the network layer. This method is expected to initialize the parts of the
        /// context specific to the layer and return the function pointers for the layer's
        /// operations. If the layer requires any padding for its headers, it should also modify the
        /// accumulated packet padding passed in as a reference.
        /// </summary>
        /// <param name="connections">
        /// Connection list of the layer below (if any). If the layer must keep track of its own
        /// connections, it should save this parameter in its context and provide a new connection
        /// list through this argument (that it will probably want to save in its context too).
        /// </param>
        /// <param name="ctx">Context for the network layers.</param>
        /// <param name="padding">Accumulated packet padding for the layer headers.</param>
        /// <param name="operations">Function pointers for the layer's operations.</param>
        /// <exception cref="Exception">
        /// If the layer fails to initialize for any reason, it should throw an exception. The
        /// exception and its message will be logged as an error and the layer will be skipped in
        /// the network stack.
        /// </exception>
        void Initialize(ref ConnectionList connections, ref NetworkLayerContext ctx, ref int padding, out NetworkLayerOperations operations);
    }

    /// <summary>Container for the function pointers for a network layer's operations.</summary>
    internal struct NetworkLayerOperations
    {
        /// <summary>Delegate for the dispose layer operation.</summary>
        /// <remarks>Only dispose of the parts the layer itself is responsible for!</remarks>
        /// <param name="ctx">Context for the network layers.</param>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void DisposeDelegate(ref NetworkLayerContext ctx);

        /// <summary>Delegate for the receive layer operation.</summary>
        /// <param name="ctx">Context for the network layers.</param>
        /// <param name="queue">Queue of received packets.</param>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void ReceiveDelegate(ref NetworkLayerContext ctx, ref PacketsQueue queue);

        /// <summary>Delegate for the send layer operation.</summary>
        /// <param name="ctx">Context for the network layers.</param>
        /// <param name="queue">Queue of packets to send.</param>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void SendDelegate(ref NetworkLayerContext ctx, ref PacketsQueue queue);

        /// <summary>Function pointer for the dispose operation.</summary>
        public FunctionPointer<DisposeDelegate> Dispose;

        /// <summary>Function pointer for the receive operation.</summary>
        public FunctionPointer<ReceiveDelegate> Receive;

        /// <summary>Function pointer for the send operation.</summary>
        public FunctionPointer<SendDelegate> Send;
    }

#pragma warning disable CS0282
    /// <summary>
    /// Context structure passed to all layers' operations. Anything that a layer needs to access
    /// within one of its function pointers must be stored in this. For this reason, the structure
    /// is partial and can be extended by layers that need to store additional data in it. Usually
    /// this will be done by adding a single structure field to the context named after the layer.
    /// Top-level fields not inside such a structure are expected to be useful to all layers.
    /// </summary>
    internal partial struct NetworkLayerContext
    {
        /// <summary>Current settings for the driver.</summary>
        public NetworkSettings Settings;

        /// <summary>Current update time in milliseconds.</summary>
        public long Time;

        /// <summary>Receive operation result. Only valid during receive operations.</summary>
        public OperationResult ReceiveResult;
    }
#pragma warning restore CS0282
}
