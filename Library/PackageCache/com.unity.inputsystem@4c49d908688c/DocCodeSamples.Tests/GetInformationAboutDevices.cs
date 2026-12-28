namespace DocCodeSamples.Tests
{
    using UnityEngine;
    using UnityEngine.InputSystem;

    internal class GetInformationAboutDevices
    {
        void ListDevices()
        {
            #region listDevices
            // List every connected device.
            foreach (var device in InputSystem.devices)
                Debug.Log(device.name);

            // List only the connected gamepads.
            foreach (var gamepad in Gamepad.all)
                Debug.Log(gamepad.name);
            #endregion
        }

        void GetDevices(int deviceId)
        {
            #region getDevice
            // The gamepad that was used or connected most recently.
            var gamepad = Gamepad.current;

            // The pointer device (mouse, pen, or touchscreen) that received input most recently.
            var pointer = InputSystem.GetDevice<Pointer>();

            // The device whose name or layout is "Keyboard".
            var keyboard = InputSystem.GetDevice("Keyboard");

            // The device with the given ID.
            var device = InputSystem.GetDeviceById(deviceId);
            #endregion
        }

        void ReadInformation(InputDevice device)
        {
            #region readInformation
            Debug.Log($"Name: {device.name}");
            Debug.Log($"Display name: {device.displayName}");
            Debug.Log($"Layout: {device.layout}");
            Debug.Log($"ID: {device.deviceId}");
            Debug.Log($"Product: {device.description.product}");
            Debug.Log($"Manufacturer: {device.description.manufacturer}");
            Debug.Log($"Interface: {device.description.interfaceName}");
            Debug.Log($"Usages: {string.Join(", ", device.usages)}");
            Debug.Log($"Native: {device.native}");
            Debug.Log($"Enabled: {device.enabled}");
            Debug.Log($"Last update time: {device.lastUpdateTime}");
            #endregion
        }
    }
}
