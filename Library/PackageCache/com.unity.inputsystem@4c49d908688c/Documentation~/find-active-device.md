---
uid: input-system-find-active-device
---

# Find the device a player is using

Find out which input device a player used most recently, for example, to show button prompts that match it.

Players often change devices, such as from a keyboard and mouse to a gamepad. To show the right button prompts or icons, your game needs to know which device the player used last. How you find out depends on your workflow.

## Find the device with the Player Input component

If you use the [Player Input component](player-input-component.md):

- To get the player's current control scheme, such as `Gamepad` or `Keyboard&Mouse`, refer to [`PlayerInput.currentControlScheme`](xref:UnityEngine.InputSystem.PlayerInput) for detailed information. 
- To get the devices paired with the player, refer to [`PlayerInput.devices`](xref:UnityEngine.InputSystem.PlayerInput.devices). 
- To find out when the control scheme changes, respond to the `OnControlsChanged` message or the [`onControlsChanged`](xref:UnityEngine.InputSystem.PlayerInput.onControlsChanged) event. 

For more information, refer to [Select a notification behavior](select-notification-behavior.md).

## Find the device that performed an action

If you don't use the Player Input component, track the device that performs each action.

To track the device that the player most recently used to perform an action:

1. Create a C# script with the following code, and add it to a GameObject in your scene:

    [!code-cs[findActiveDevice](../DocCodeSamples.Tests/FindActiveDevice.cs)]

    The script subscribes to [`InputSystem.onActionChange`](xref:UnityEngine.InputSystem.InputSystem), which reports changes to all enabled actions. When the player performs an action, the script reads the device from the action's [`activeControl`](xref:UnityEngine.InputSystem.InputAction).

   For pass-through actions, the script ignores controls that aren't actuated, so that a control returning to its default value, such as a mouse delta resetting to zero, doesn't change the device.

3. Replace the `Debug.Log` call with code that updates your button prompts.

To show the right icon for each binding on the new device, refer to [Display bindings to users](display-bindings.md).

## Find the last device of a type

To get the device of a particular type that the player used most recently, use its `current` property, such as [`Gamepad.current`](xref:UnityEngine.InputSystem.Gamepad.current) or [`Keyboard.current`](xref:UnityEngine.InputSystem.Keyboard.current). These properties tell you which gamepad or keyboard the player used last, but not whether the player used a gamepad or a keyboard more recently.

## Additional resources

* [Query and control gamepads in code](query-gamepads.md)
* [Monitor devices](monitor-devices.md)
* [Common input tasks](HowDoI.md)
