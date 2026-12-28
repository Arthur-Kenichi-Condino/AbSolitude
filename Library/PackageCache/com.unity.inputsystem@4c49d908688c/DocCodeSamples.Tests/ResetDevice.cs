namespace DocCodeSamples.Tests
{
    using UnityEngine.InputSystem;

    internal class ResetDevice
    {
        void ResetGamepad()
        {
            #region resetDevice
            InputSystem.ResetDevice(Gamepad.current);
            #endregion
        }
    }
}
