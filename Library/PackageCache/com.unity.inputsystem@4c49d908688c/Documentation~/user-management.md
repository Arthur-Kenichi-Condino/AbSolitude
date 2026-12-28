---
uid: input-system-user-management
---

# User management with scripts

Pair input devices with individual users and respond when a user's device disconnects or reconnects.

The [`InputUser`](xref:UnityEngine.InputSystem.Users.InputUser) API manages users and their paired input devices at a lower level than the [Player Input component](player-input-component.md) and the [Player Input Manager component](player-input-manager-component.md). Use it when you need more control than those components give you, for example to manage platform user accounts or to pair devices yourself.

| Topic | Description |
| :--- | :--- |
| **[About user management](about-user-management.md)** | Understand how the Input System represents each person using your application, and the input devices paired with them. |
| **[Pair an input device with a user](create-user-paired-with-input-device.md)** | Pair an input device with a new or existing user, then associate actions and a control scheme with that user. |
| **[Add a user when a player presses a button](add-user-when-player-joins.md)** | Listen for input from unpaired devices and create a user for each new player who presses a button. |
| **[Handle device disconnection](handle-loss-of-device.md)** | Get notified when a user's paired input device disconnects, and learn how the Input System re-pairs it when it reconnects. |

## Additional resources

- [Debug users and PlayerInput](debug-users-playerinput.md)
- [The Player Input component](player-input-component.md)
- [The Player Input Manager component](player-input-manager-component.md)
- [Control schemes](control-schemes.md)
- [Device usages](device-usages.md)
