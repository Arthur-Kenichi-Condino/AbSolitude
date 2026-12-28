using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Users;

namespace DocCodeSamples.Tests
{
    public class AddUserWhenPlayerJoins : MonoBehaviour
    {
        #region addUserWhenPlayerJoins
        void OnEnable()
        {
            // Start detecting activity on devices that aren't paired with a user.
            ++InputUser.listenForUnpairedDeviceActivity;
            InputUser.onUnpairedDeviceUsed += OnUnpairedDeviceUsed;
        }

        void OnDisable()
        {
            InputUser.onUnpairedDeviceUsed -= OnUnpairedDeviceUsed;
            --InputUser.listenForUnpairedDeviceActivity;
        }

        void OnUnpairedDeviceUsed(InputControl control, InputEventPtr eventPtr)
        {
            // Ignore everything except button presses.
            if (!(control is ButtonControl))
                return;

            // Create a new user for the player and pair the device with it.
            var user = InputUser.PerformPairingWithDevice(control.device);
            Debug.Log($"Player joined with {control.device.displayName}: {user}");
        }
        #endregion
    }
}
