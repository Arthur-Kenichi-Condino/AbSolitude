namespace DocCodeSamples.Tests
{
    using UnityEngine.InputSystem;
    using UnityEngine.InputSystem.Layouts;

    internal class CreateDevice
    {
        void AddDevices()
        {
            #region addDevice
            // Add a gamepad. This bypasses the matching process and creates
            // a device directly
            // with the Gamepad layout.
            InputSystem.AddDevice<Gamepad>();

            // Add a device such that the matching process is employed:
            InputSystem.AddDevice(new InputDeviceDescription
            {
                interfaceName = "XInput",
                product = "Xbox Controller",
            });
            #endregion
        }
    }
}
