---
uid: input-system-user-paired-with-device
---

# Manage input device pairing

Pair an input device with a new or existing user, then associate actions and a control scheme with that user.

Use [`InputUser.PerformPairingWithDevice`](xref:UnityEngine.InputSystem.Users.InputUser.PerformPairingWithDevice*) to pair an [`InputDevice`](xref:UnityEngine.InputSystem.InputDevice) with a user. A user can have several paired devices, and you can pair the same device with more than one user. Call `PerformPairingWithDevice` from your own script at the point where you know which device belongs to which player, for example when a player [presses a button to join](add-user-when-player-joins.md) or when your game starts.

## Pair a device with a user

You can pair a device with a new user or with an existing user. In both cases, the Input System sends notifications through [`InputUser.onChange`](xref:UnityEngine.InputSystem.Users.InputUser.onChange):

- [`InputUserChange.Added`](xref:UnityEngine.InputSystem.Users.InputUserChange.Added), if the method creates a user.
- [`InputUserChange.DevicePaired`](xref:UnityEngine.InputSystem.Users.InputUserChange.DevicePaired), for each device it pairs.

### Pair a device with a new user

To create a user and pair a device with it, call [`InputUser.PerformPairingWithDevice`](xref:UnityEngine.InputSystem.Users.InputUser.PerformPairingWithDevice*) and pass the device. The method creates a new user and returns it.

[!code-cs[pairDevice](../DocCodeSamples.Tests/CreateUserPairedWithInputDevice.cs#pairDevice)]

### Pair a device with an existing user

To pair a device with an existing user, such as a user that an earlier call to `PerformPairingWithDevice` returned, call `InputUser.PerformPairingWithDevice` and pass that user as the `user` argument. By default, the method adds the device to the devices already paired with that user. To unpair those devices first, pass [`InputUserPairingOptions.UnpairCurrentDevicesFromUser`](xref:UnityEngine.InputSystem.Users.InputUserPairingOptions.UnpairCurrentDevicesFromUser) as the `options` argument.

## Associate actions and a control scheme with the user

By default, an action responds to every device that matches its bindings, whichever user the device is paired with. In local multiplayer, this means one player's gamepad can trigger every player's actions. To give each user their own input, associate actions and a control scheme with the user:

- Associating actions with the user restricts the actions to the devices paired with that user.
- Activating a control scheme restricts the actions to the bindings in that control scheme. If you don't activate a control scheme, the actions use all their bindings.

To associate actions and a control scheme with the user:

1. Create a copy of your actions for the user, for example with [`Object.Instantiate`](xref:UnityEngine.Object.Instantiate*) on your `InputActionAsset`. `AssociateActionsWithUser` restricts the action collection itself to the user's devices, so if several users share one `InputActionAsset`, each new association overrides the previous one and every user's actions respond only to the last user's devices.
1. Call [`user.AssociateActionsWithUser`](xref:UnityEngine.InputSystem.Users.InputUser.AssociateActionsWithUser*) and pass the copy.
1. Use [`InputControlScheme.FindControlSchemeForDevice`](xref:UnityEngine.InputSystem.InputControlScheme.FindControlSchemeForDevice*) to find a [control scheme](control-schemes.md) that matches the device.
1. Call [`user.ActivateControlScheme`](xref:UnityEngine.InputSystem.Users.InputUser.ActivateControlScheme*) and pass the control scheme.
1. Call [`Enable`](xref:UnityEngine.InputSystem.InputActionAsset.Enable*) on the copy, so the user's actions respond to input.

The following example continues from the previous one. It creates a copy of an `InputActionAsset`, associates the copy with the new user, finds the control scheme that matches the user's device and activates it, then enables the copy. If no control scheme matches the device, the example doesn't activate one, so the actions use all their bindings on the user's devices.

[!code-cs[activateControlScheme](../DocCodeSamples.Tests/CreateUserPairedWithInputDevice.cs#activateControlScheme)]

When you remove the user, destroy its copy of the actions with [`Object.Destroy`](xref:UnityEngine.Object.Destroy*).

The user's [`controlSchemeMatch`](xref:UnityEngine.InputSystem.Users.InputUser.controlSchemeMatch) property reports whether the paired devices satisfy the control scheme. To pair any unpaired devices the control scheme still needs, call `AndPairRemainingDevices` on the result of `ActivateControlScheme`.

## Query or remove device pairings

Use the following members to query and remove device pairings:

- The user's [`pairedDevices`](xref:UnityEngine.InputSystem.Users.InputUser.pairedDevices) property lists the devices paired with the user.
- [`InputUser.FindUserPairedToDevice`](xref:UnityEngine.InputSystem.Users.InputUser.FindUserPairedToDevice*) returns a user a device is paired with, or `null` if the device is unpaired. If several users share the device, the method returns one of them.
- [`user.UnpairDevice`](xref:UnityEngine.InputSystem.Users.InputUser.UnpairDevice*) removes one device from the user. If the device isn't paired with the user, the method does nothing.
- [`user.UnpairDevices`](xref:UnityEngine.InputSystem.Users.InputUser.UnpairDevices*) removes all devices from the user.
- [`user.UnpairDevicesAndRemoveUser`](xref:UnityEngine.InputSystem.Users.InputUser.UnpairDevicesAndRemoveUser*) removes all devices and then removes the user.

[!code-cs[queryAndUnpair](../DocCodeSamples.Tests/CreateUserPairedWithInputDevice.cs#queryAndUnpair)]

## Additional resources

- [About user management](about-user-management.md)
- [Add a user when a player presses a button](add-user-when-player-joins.md)
- [Handle device disconnection](handle-loss-of-device.md)
- [Control schemes](control-schemes.md)
- [`InputUser` API reference](xref:UnityEngine.InputSystem.Users.InputUser)
