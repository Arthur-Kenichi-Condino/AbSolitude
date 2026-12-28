---
uid: input-system-user-management-join
---

# Add a user when a player presses a button

Listen for input from unpaired devices and create a user for each new player who presses a button.

Use this approach when you need more control over how players join than the [Player Input Manager component](player-input-manager-component.md) gives you, for example to choose which controls let a player join.

## Listen for input from unpaired devices

To create a user when a player presses a button on an unpaired device:

1. Increment [`InputUser.listenForUnpairedDeviceActivity`](xref:UnityEngine.InputSystem.Users.InputUser.listenForUnpairedDeviceActivity) to turn on detection of unpaired device activity. Detection is off by default and has a performance cost, so turn it on only while players can join.
1. Subscribe to [`InputUser.onUnpairedDeviceUsed`](xref:UnityEngine.InputSystem.Users.InputUser.onUnpairedDeviceUsed). The Input System calls the callback for each control that a player actuates on an unpaired device. It ignores noisy and synthetic controls.
1. In the callback, check that the control is a [`ButtonControl`](xref:UnityEngine.InputSystem.Controls.ButtonControl), so that stick movement doesn't add players.
1. Call [`InputUser.PerformPairingWithDevice`](xref:UnityEngine.InputSystem.Users.InputUser.PerformPairingWithDevice*) and pass `control.device` to create a user and pair the device with it.
1. When players can no longer join, unsubscribe from the event and decrement `listenForUnpairedDeviceActivity`.

## Add players automatically when they press a button on an unpaired device

To let players join automatically when they press a button on an unpaired device:

1. Create a C# script with the following code:

        [!code-cs[addUserWhenPlayerJoins](../DocCodeSamples.Tests/AddUserWhenPlayerJoins.cs#addUserWhenPlayerJoins)]
1. Attach the script to a GameObject in your scene.
1. Enter Play mode.
1. Press a button on an unpaired device to add a player.        

The script creates an InputUser, pairs the device with the user, and logs the device and user to the Console.

> [!NOTE]
> After the script pairs a device in the callback, the Input System doesn’t invoke the callback for other controls actuated in the same input event. This ensures that a single button press adds only one player.

## Additional resources

- [About user management](about-user-management.md)
- [Pair an input device with a user](create-user-paired-with-input-device.md)
- [The Player Input Manager component](player-input-manager-component.md)
- [`InputUser` API reference](xref:UnityEngine.InputSystem.Users.InputUser)
