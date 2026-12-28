using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Users;

namespace DocCodeSamples.Tests
{
    public class HandleDeviceDisconnection : MonoBehaviour
    {
        #region handleDeviceDisconnection
        void OnEnable()
        {
            InputUser.onChange += OnUserChange;
        }

        void OnDisable()
        {
            InputUser.onChange -= OnUserChange;
        }

        void OnUserChange(InputUser user, InputUserChange change, InputDevice device)
        {
            switch (change)
            {
                case InputUserChange.DeviceLost:
                    // Pause the game and prompt the player to reconnect the device.
                    Time.timeScale = 0;
                    Debug.Log($"Lost {device.displayName}. Reconnect it to continue.");
                    break;

                case InputUserChange.DeviceRegained:
                    Debug.Log($"Regained {device.displayName}.");
                    break;
            }

            // The Input System can also clear lost devices without sending DeviceRegained,
            // for example when the user switches control scheme or is removed.
            // So after every change, resume if no user is still waiting for a lost device.
            if (Time.timeScale == 0 && !AnyUserHasLostDevices())
                Time.timeScale = 1;
        }

        bool AnyUserHasLostDevices()
        {
            foreach (var inputUser in InputUser.all)
            {
                if (inputUser.lostDevices.Count > 0)
                    return true;
            }
            return false;
        }
        #endregion
    }
}
