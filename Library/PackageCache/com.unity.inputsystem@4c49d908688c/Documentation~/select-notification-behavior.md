---
uid: input-system-select-notification-behavior
---

# Select a notification behavior

You can use the [`Behavior`](xref:UnityEngine.InputSystem.PlayerInput) property in the Inspector to determine how a `PlayerInput` component notifies game code when something related to the player has occurred.

The following options are available:

| Behavior value (UI) | Description | Matching enum value |
| -- | -- | -- |
| **Send Messages** | Uses [`GameObject.SendMessage`](https://docs.unity3d.com/ScriptReference/GameObject.SendMessage.html) on the `GameObject` that the `PlayerInput` component belongs to. | [`SendMessages`](xref:UnityEngine.InputSystem.PlayerNotifications.SendMessages) |
| **Broadcast Messages** | Uses [`GameObject.BroadcastMessage`](https://docs.unity3d.com/ScriptReference/GameObject.BroadcastMessage.html) on the `GameObject` that the `PlayerInput` component belongs to. This broadcasts the message down the `GameObject` hierarchy. | [`BroadcastMessages`](xref:UnityEngine.InputSystem.PlayerNotifications.BroadcastMessages) |
| **Invoke Unity Events** | Uses a separate [`UnityEvent`](https://docs.unity3d.com/ScriptReference/Events.UnityEvent.html) for each type of message. When you select this option, the events available on the `PlayerInput` are accessible from the **Events** foldout. Expand an action map under **Events** to see an event for each action in that map. If you haven't assigned an action asset to **Actions**, only the device events appear. Events triggered for actions receive the same argument as the  [`started`, `performed`, and `canceled` callbacks](xref:input-system-set-callbacks-actions#action-callbacks).<br><br>![PlayerInput UnityEvents](Images/MyPlayerActionEvents.png) | [`InvokeUnityEvents`](xref:UnityEngine.InputSystem.PlayerNotifications.InvokeUnityEvents) |
| **Invoke CSharp Events** | Similar to **Invoke Unity Events**, but uses plain C# events exposed by the `PlayerInput` API. You can't configure these events in the Inspector. Instead, register callbacks for the events in your scripts.<br><br>The following events are available:<br><br><ul><li>[`onActionTriggered`](xref:UnityEngine.InputSystem.PlayerInput.onActionTriggered) (collective event for all actions on the player)</li><li>[`onDeviceLost`](xref:UnityEngine.InputSystem.PlayerInput.onDeviceLost)</li><li>[`onDeviceRegained`](xref:UnityEngine.InputSystem.PlayerInput.onDeviceRegained)</li><li>[`onControlsChanged`](xref:UnityEngine.InputSystem.PlayerInput.onControlsChanged)</li></ul>For an example, refer to [Respond to C# events](#respond-to-c-events). | [`InvokeCSharpEvents`](xref:UnityEngine.InputSystem.PlayerNotifications.InvokeCSharpEvents) |

In addition to per-action notifications, `PlayerInput` sends the following general notifications:

| Notification | Description |
| -- | -- |
| [`DeviceLostMessage`](xref:UnityEngine.InputSystem.PlayerInput.DeviceLostMessage) | The player has lost one of the Devices assigned to it. This can happen, for example, if a wireless device runs out of battery. |
| [`DeviceRegainedMessage`](xref:UnityEngine.InputSystem.PlayerInput.DeviceRegainedMessage) | Notification that triggers when the player recovers from Device loss and is good to go again. |
| [`ControlsChangedMessage`](xref:UnityEngine.InputSystem.PlayerInput.ControlsChangedMessage) | The controls bound to the player's actions have changed. This can happen when the player's control scheme or paired devices change, or after rebinding or a change to the keyboard layout. Use this event to refresh binding labels. |

## Respond to C# events

When **Behavior** is set to **Invoke CSharp Events**, subscribe to the events on the `PlayerInput` component from your own script. The following example subscribes in `OnEnable` and unsubscribes in `OnDisable`, so the events stop calling the script when it's disabled. Because [`onActionTriggered`](xref:UnityEngine.InputSystem.PlayerInput.onActionTriggered) is called for every action on the player, in every phase, the example checks the action name and phase:

[!code-cs[playerInputCSharpEvents](../DocCodeSamples.Tests/PlayerInputCSharpEvents.cs)]
