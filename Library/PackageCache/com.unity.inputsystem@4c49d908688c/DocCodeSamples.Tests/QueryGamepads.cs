namespace DocCodeSamples.Tests
{
    using UnityEngine;
    using UnityEngine.InputSystem;
    using UnityEngine.InputSystem.Layouts;
    using UnityEngine.InputSystem.LowLevel;

    internal class QueryGamepads
    {
        void ListDevices()
        {
            #region listDevices
            var devices = InputSystem.devices;
            #endregion
        }

        void ListenForDeviceChanges()
        {
            #region deviceChange
            InputSystem.onDeviceChange +=
                (device, change) =>
                {
                    if (change == InputDeviceChange.Added || change == InputDeviceChange.Removed)
                    {
                        Debug.Log($"Device '{device}' was {change}");
                    }
                };
            #endregion
        }

        void FindGamepadsAndJoysticks()
        {
            #region findGamepadsAndJoysticks
            var devices = InputSystem.devices;
            for (var i = 0; i < devices.Count; ++i)
            {
                var device = devices[i];
                if (device is Joystick || device is Gamepad)
                {
                    Debug.Log("Found " + device);
                }
            }
            #endregion
        }

        void AccessButton()
        {
            #region gamepadButtonAccessor
            var leftShoulder = Gamepad.current.leftShoulder;
            #endregion
        }

        void AccessButtonAliases()
        {
            #region gamepadButtonAliases
            var northButton = Gamepad.current.buttonNorth;
            var sameButtonXbox = Gamepad.current.yButton;
            var sameButtonPlayStation = Gamepad.current.triangleButton;
            #endregion
        }
    }

    #region stickDeadzoneState
    /// <summary>
    /// Example state struct for a gamepad with a deadzone on each stick.
    /// </summary>
    public struct MyGamepadState
    {
        /// <summary>
        /// Left stick value, with a stick deadzone processor applied.
        /// </summary>
        [InputControl(layout = "Stick", processors = "stickDeadzone(min=0.125,max=0.925)")]
        public Vector2 leftStick;

        /// <summary>
        /// Right stick value, with a stick deadzone processor applied.
        /// </summary>
        [InputControl(layout = "Stick", processors = "stickDeadzone(min=0.125,max=0.925)")]
        public Vector2 rightStick;
    }
    #endregion
}
