using System.Runtime.InteropServices;
using UnityEngine.InputSystem.Utilities;
using UnityEngineInternal.Input;

namespace UnityEngine.InputSystem.LowLevel
{
    /// <summary>
    /// Queries whether the platform supports touch pressure.
    /// </summary>
    /// <remarks>
    /// Sent through <see cref="InputManager.ExecuteSystemCommand{TCommand}"/> rather than
    /// <see cref="InputDevice.ExecuteCommand{TCommand}"/>.
    /// </remarks>
    /// <seealso cref="Touchscreen.isPressureSupported"/>
    [StructLayout(LayoutKind.Explicit, Size = kSize)]
    internal struct QueryTouchPressureSupportedCommand : IInputDeviceCommandInfo
    {
        public static FourCC Type => new FourCC(NativeInputCapabilities.queryTouchPressureSupported);

        internal const int kSize = InputDeviceCommand.kBaseCommandSize + sizeof(byte);

        [FieldOffset(0)]
        public InputDeviceCommand baseCommand;

        [FieldOffset(InputDeviceCommand.kBaseCommandSize)]
        public CapabilityState isSupported;

        public FourCC typeStatic => Type;

        public static QueryTouchPressureSupportedCommand Create()
        {
            return new QueryTouchPressureSupportedCommand
            {
                baseCommand = new InputDeviceCommand(Type, kSize),
                isSupported = CapabilityState.Unknown
            };
        }
    }
}
