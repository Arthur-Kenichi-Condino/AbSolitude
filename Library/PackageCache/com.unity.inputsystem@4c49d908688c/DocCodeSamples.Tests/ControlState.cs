namespace DocCodeSamples.Tests
{
    using UnityEngine.InputSystem;

    internal class ControlState
    {
        void ReadStickX()
        {
            #region readValue
            Gamepad.current.leftStick.x.ReadValue();
            #endregion
        }
    }
}
