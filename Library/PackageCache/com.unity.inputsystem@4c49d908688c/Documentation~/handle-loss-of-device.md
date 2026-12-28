---
uid: input-system-handle-device-loss
---

# Handle device disconnection

Get notified when a user's paired input device disconnects, and learn how the Input System re-pairs it when it reconnects.

When a device paired with a user is removed, for example because a wireless gamepad runs out of battery, the Input System adds the device to the user's [`lostDevices`](xref:UnityEngine.InputSystem.Users.InputUser.lostDevices) list and unpairs it from the user. It raises [`InputUserChange.DeviceLost`](xref:UnityEngine.InputSystem.Users.InputUserChange.DeviceLost) and then [`InputUserChange.DeviceUnpaired`](xref:UnityEngine.InputSystem.Users.InputUserChange.DeviceUnpaired) through [`InputUser.onChange`](xref:UnityEngine.InputSystem.Users.InputUser.onChange).

When a device in the `lostDevices` list is added back, the Input System removes it from the list, raises [`InputUserChange.DeviceRegained`](xref:UnityEngine.InputSystem.Users.InputUserChange.DeviceRegained), and pairs the device with the user again, which also raises `DevicePaired`.

The Input System pairs a lost device again only while the device is in the `lostDevices` list. It clears the list  when you do the following:

- Activate a different control scheme for the user, and the user's paired devices satisfy it. Calling `AssociateActionsWithUser` while a control scheme is active also reactivates the scheme and clears the list.
- Call `UnpairDevices` on the user, or call `PerformPairingWithDevice` with the [`InputUserPairingOptions.UnpairCurrentDevicesFromUser`](xref:UnityEngine.InputSystem.Users.InputUserPairingOptions.UnpairCurrentDevicesFromUser) option.
- Remove the user.

Pairing a replacement device with the user doesn't clear the list on its own, so if the original device reconnects later, the Input System pairs it with the user too. To replace a lost device permanently, pair the replacement with the `UnpairCurrentDevicesFromUser` option.

When your code unpairs a device on purpose, the Input System raises only `DeviceUnpaired` and doesn't add the device to `lostDevices`. If you respond to `DeviceUnpaired`, check whether the device is in the user's `lostDevices` list to tell a lost device from one your code unpaired.

## Respond to device loss and reconnection

To respond when a user's device is lost or regained:

1. Create a `MonoBehaviour` script and attach it to a GameObject that stays active for as long as you want to detect device loss, such as a game manager GameObject. `InputUser.onChange` is a static event that reports changes for every user, so one script can handle all users.
1. In the script's `OnEnable` method, subscribe to [`InputUser.onChange`](xref:UnityEngine.InputSystem.Users.InputUser.onChange).
1. In the callback, respond to `InputUserChange.DeviceLost`. For example, pause the game and show a prompt.
1. After every change, check whether any user in [`InputUser.all`](xref:UnityEngine.InputSystem.Users.InputUser.all) still has lost devices, and resume only when none do. Don't resume only on `DeviceRegained`, because the Input System can also clear the `lostDevices` list without raising it, as described in the preceding list of cases.
1. In the script's `OnDisable` method, unsubscribe from `InputUser.onChange`.

[!code-cs[handleDeviceDisconnection](../DocCodeSamples.Tests/HandleDeviceDisconnection.cs#handleDeviceDisconnection)]

When a user's device is removed, the game pauses and logs a message. When no user has a lost device left, either because the Input System pairs the device with the user again or because it clears the `lostDevices` list, the script resumes the game. To try the script, attach it to a GameObject in a scene where devices are paired with users, for example by a [Player Input component](player-input-component.md). Enter Play mode, then disconnect a paired gamepad.

> [!NOTE]
> If the [Update Mode](update-mode.md) is set to **Process Events In Fixed Update**, setting `Time.timeScale` to 0 stops the Input System from processing input, so the device can't reconnect. With the default update mode, this isn't a problem. If you use **Process Events In Fixed Update**, pause the game in a way that doesn't rely on `Time.timeScale`.

## Additional resources

- [About user management](about-user-management.md)
- [Select a notification behavior](select-notification-behavior.md) for the device lost and device regained events of the [Player Input component](player-input-component.md)
- [Debug users and PlayerInput](debug-users-playerinput.md)
