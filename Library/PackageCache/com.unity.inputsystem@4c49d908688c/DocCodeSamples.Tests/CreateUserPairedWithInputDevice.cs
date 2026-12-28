namespace DocCodeSamples.Tests
{
    using UnityEngine;
    using UnityEngine.InputSystem;
    using UnityEngine.InputSystem.Users;

    internal class CreateUserPairedWithInputDevice
    {
        InputUser PairDeviceAndActivateScheme(InputDevice device, InputActionAsset actionsAsset)
        {
            #region pairDevice
            // Create a new user and pair the device with it.
            var user = InputUser.PerformPairingWithDevice(device);
            #endregion

            #region activateControlScheme
            // Give the user its own copy of the actions, so that other users' devices don't affect them.
            var actions = UnityEngine.Object.Instantiate(actionsAsset);

            // Restrict the actions to the devices paired with the user.
            user.AssociateActionsWithUser(actions);

            // Find a control scheme that matches the device, then activate it.
            var scheme = InputControlScheme.FindControlSchemeForDevice(device, user.actions.controlSchemes);
            if (scheme != null)
                user.ActivateControlScheme(scheme.Value);

            // Enable the user's actions so they respond to input.
            actions.Enable();
            #endregion

            return user;
        }

        void QueryAndRemovePairings(InputUser user, InputDevice device)
        {
            #region queryAndUnpair
            // List the devices paired with the user.
            foreach (var pairedDevice in user.pairedDevices)
                Debug.Log($"{pairedDevice.displayName} is paired with user {user.index}.");

            // Unpair one device from the user. If the device isn't paired with this user, the method does nothing.
            user.UnpairDevice(device);

            // Unpair all devices from the user.
            user.UnpairDevices();

            // Unpair all devices from the user and remove the user.
            user.UnpairDevicesAndRemoveUser();
            #endregion
        }
    }
}
