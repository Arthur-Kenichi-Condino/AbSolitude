namespace DocCodeSamples.Tests
{
    using UnityEngine.InputSystem;

    internal class MonitorDevices
    {
        void ListenForDeviceChanges()
        {
            #region deviceChanges
            InputSystem.onDeviceChange +=
                (device, change) =>
                {
                    switch (change)
                    {
                        case InputDeviceChange.Added:
                            // New Device.
                            break;
                        case InputDeviceChange.Disconnected:
                            // Device got unplugged.
                            break;
                        case InputDeviceChange.Reconnected:
                            // Plugged back in.
                            break;
                        case InputDeviceChange.Removed:
                            // Remove from Input System entirely; by default, Devices stay in the system once discovered.
                            break;
                        default:
                            // See InputDeviceChange reference for other event types.
                            break;
                    }
                };
            #endregion
        }
    }
}
