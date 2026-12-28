namespace DocCodeSamples.Tests
{
    using UnityEngine;
    using UnityEngine.InputSystem;

    internal class CorrespondingOldNewApi
    {
        void FindActions()
        {
            #region findActions
            // A 2D axis action named "Move"
            InputAction moveAction = InputSystem.actions.FindAction("Move");

            // A button action named "Jump"
            InputAction jumpAction = InputSystem.actions.FindAction("Jump");
            #endregion
        }

        void CheckCachedDevice()
        {
            #region cachedDeviceChecks
            // Cached once, for example in a field holding the pad assigned to a player.
            var gamepad = Gamepad.current;

            // The pad is then unplugged, so the Input System removes the device.
            Debug.Log(gamepad.enabled);   // True. Removing a device does not disable it.
            Debug.Log(gamepad.added);     // False. It is no longer in InputSystem.devices.

            // So a cached reference needs both checks, where reading current needs only enabled.
            if (gamepad.added && gamepad.enabled)
                Debug.Log(gamepad.leftStick.ReadValue());
            #endregion
        }
    }
}
