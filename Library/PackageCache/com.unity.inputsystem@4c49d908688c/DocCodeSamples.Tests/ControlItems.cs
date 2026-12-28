namespace DocCodeSamples.Tests
{
    using UnityEngine.InputSystem.Layouts;
    using UnityEngine.InputSystem.LowLevel;
    using UnityEngine.InputSystem.Utilities;

    internal struct ControlItemsState : IInputStateTypeInfo
    {
        public FourCC format => new FourCC('C', 'I', 'T', 'M');

        #region modifyChildControl
        // Add a dpad Control.
        [InputControl(name = "dpad", layout = "Dpad")]
        // And now modify the properties of the "up" Control that was added by the
        // "Dpad" layout above.
        [InputControl(name = "dpad/up", displayName = "DPADUP")]
        public int buttons;
        #endregion
    }
}
