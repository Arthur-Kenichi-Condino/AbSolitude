using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

namespace DocCodeSamples.Tests.AddLayoutFromCs
{
    #region deviceClass
    // The InputControlLayout attribute is not strictly necessary here.
    // However, you can use it to set additional properties (such as
    // a custom display name for the layout).
    [InputControlLayout]
    public class MyDevice : InputDevice
    {
        [InputControl]
        public AxisControl axis { get; private set; }
        [InputControl]
        public ButtonControl button { get; private set; }

        protected override void FinishSetup()
        {
            base.FinishSetup();

            axis = GetChildControl<AxisControl>("axis");
            button = GetChildControl<ButtonControl>("button");
        }
    }
    #endregion

    internal class AddLayoutFromCsRegistration
    {
        void Register()
        {
            #region registerLayout
            // Note: This should generally be done from InitializeOnLoad/
            // RuntimeInitializeOnLoad code.
            InputSystem.RegisterLayout<MyDevice>();
            #endregion
        }
    }
}

namespace DocCodeSamples.Tests.AddLayoutFromCs.StateStruct
{
    #region stateStruct
    public struct MyDeviceState : IInputStateTypeInfo
    {
        public FourCC format => new FourCC('M', 'D', 'E', 'V');

        [InputControl(name = "button1", layout = "Button", bit = 0)]
        [InputControl(name = "button2", layout = "Button", bit = 1)]
        [InputControl(name = "dpad", layout = "Dpad", bit = 2, sizeInBits = 4)]
        [InputControl(name = "dpad/up", bit = 2)]
        [InputControl(name = "dpad/down", bit = 3)]
        [InputControl(name = "dpad/left", bit = 4)]
        [InputControl(name = "dpad/right", bit = 5)]
        public int buttons;

        [InputControl(layout = "Stick")]
        public Vector2 stick;

        [InputControl(layout = "Axis")] // Automatically converts from byte to float.
        public byte trigger;
    }

    // The Device must be directed to the state struct we have created.
    [InputControlLayout(stateType = typeof(MyDeviceState))]
    public class MyDevice : InputDevice
    {
    }
    #endregion
}
