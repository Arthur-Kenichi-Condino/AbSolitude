---
uid: input-system-user-management-about
---

# About user management

Understand how the Input System represents each person using your application, and the input devices paired with them.

The Input System represents each person using your application as an [`InputUser`](xref:UnityEngine.InputSystem.Users.InputUser). Use `InputUser` to:

- Pair input devices with users.
- Associate actions and control schemes with users.
- Respond when a user's device disconnects or reconnects.
- Work with platform user accounts, on platforms that support them, such as Xbox, PlayStation, and Switch. Support depends on the platform.

This page explains the relationships between users, paired devices, and lost devices to help you decide how much user management to handle yourself with `InputUser` and how much to delegate to the Player Input components.

## Users and paired devices

Each `InputUser` represents one person using the application. For local multiplayer, where several people use the same computer or device, create one user for each person.

Each user has one or more [paired devices](create-user-paired-with-input-device.md), which are the input devices that user controls the application with. Pairing works as follows:

- A user can have more than one paired device, for example, a keyboard and a mouse.
- Usually, each device is paired with only one user.
-  You can pair the same device with multiple users. For example:
  - A split keyboard, where two users share a single keyboard.
  - Hotseat play, where two users take turns on the same gamepad.

`InputUser` is a struct that identifies a user by ID, so every copy of an `InputUser` value refers to the same user.

## When to use InputUser directly

The Input System has two components that manage users for you at a higher level than `InputUser`:

- [Player Input component](player-input-component.md): Creates an `InputUser` for each player and pairs devices with it.
- [Player Input Manager component](player-input-manager-component.md): Uses `InputUser` only to detect activity on unpaired devices, so that new players can join.

Use these components when they cover your setup. Use `InputUser` directly when you need more control. For example:

- Pair devices with users yourself.
- [Add a user when a player presses a button](add-user-when-player-joins.md) without a Player Input Manager component.
- Work with platform user accounts.

You can also combine the two. For example, use the Player Input component to create users, then use `PlayerInput.user` to access each user’s `InputUser` for extra control.

## Lost devices

When a device paired with a user is removed, for example, because a wireless gamepad runs out of battery, the Input System unpairs it but keeps track of it. If the device reconnects, the Input System can pair it with the user again. The Input System:

- Moves the device to the user's [`lostDevices`](xref:UnityEngine.InputSystem.Users.InputUser.lostDevices) list.
- Sends an [`InputUserChange.DeviceLost`](xref:UnityEngine.InputSystem.Users.InputUserChange.DeviceLost) notification, followed by an `InputUserChange.DeviceUnpaired` notification.

A lost device differs from a device your code unpairs on purpose. The Input System doesn't add a device your code unpairs to `lostDevices`, and doesn't pair it with the user again when it reconnects.

For more information, refer to [Handle device disconnection](handle-loss-of-device.md).

## User management in the Editor

`InputUser` works only in Play mode and in built players. When you exit Play mode, the Input System resets all user state, and doesn't send [`InputUserChange.Removed`](xref:UnityEngine.InputSystem.Users.InputUserChange.Removed) notifications. The reset clears:

- All users and their device pairings.
- All subscriptions to [`InputUser.onChange`](xref:UnityEngine.InputSystem.Users.InputUser.onChange) and [`InputUser.onUnpairedDeviceUsed`](xref:UnityEngine.InputSystem.Users.InputUser.onUnpairedDeviceUsed).

As a result, don't rely on `Removed` notifications to clean up per-user data when you exit Play mode. Clean up that data in your own code, for example in `OnDisable`. Each time you enter Play mode, your code must create users and pair devices again.

## Additional resources

- [The Player Input component](player-input-component.md)
- [The Player Input Manager component](player-input-manager-component.md)
- [Debug users and PlayerInput](debug-users-playerinput.md)
- [Control schemes](control-schemes.md)
- [`InputUser` API reference](xref:UnityEngine.InputSystem.Users.InputUser)
