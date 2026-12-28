---
uid: input-system-configure-unity-events
---

# Configure Unity events

You can use the following properties to configure `PlayerInput`:

| Component (UI) property | Description | Matching property |
| -- | -- | -- |
| **Actions** | The set of [Input Actions](xref:input-system-actions) associated with the player. Typically you would set this to Project-Wide Actions, however you can also assign an [ActionAsset](xref:input-system-action-assets) reference instead. To receive input, each player must have an associated set of [Actions](#actions). | [`actions`](xref:UnityEngine.InputSystem.PlayerInput.actions) |
| **Default Scheme** | The [Control Scheme](xref:input-system-control-schemes) to enable by default, as defined in the [`PlayerInput.actions`](xref:UnityEngine.InputSystem.PlayerInput.actions) property. | [`defaultControlScheme`](xref:UnityEngine.InputSystem.PlayerInput.defaultControlScheme) |
| **Default Map** | The [Action Map](xref:input-system-actions) in the [`PlayerInput.actions`](xref:UnityEngine.InputSystem.PlayerInput.actions) property to enable by default. If set to `None`, then the player starts with no Actions being enabled. | [`defaultActionMap`](xref:UnityEngine.InputSystem.PlayerInput.defaultActionMap) |
| **Camera** | The individual camera associated with the player. This is only required when employing [split-screen](xref:input-system-split-screen-multiplayer) setups and has no effect otherwise. | [`camera`](xref:UnityEngine.InputSystem.PlayerInput.camera) |
| **Behavior** | How the `PlayerInput` component [notifies](select-notification-behavior.md) game code about input actions and other input-related events happening to the player or that the player initiates. | [`notificationBehavior`](xref:UnityEngine.InputSystem.PlayerInput.notificationBehavior) |

## Actions

To receive input, each player must have an associated set of Input Actions.

### Specifying the Actions to use

The simplest workflow is to use the project-wide actions defined in the [Input Actions Editor](input-actions-editor-window-reference.md). However, the Player Input component also allows you to use an [Actions Asset](action-assets.md) to specify the actions that should be used by any instance of the component. If you set the **Actions** field to **Actions Asset**, the inspector displays a field into which you can assign an actions asset, and a **Create Actions** button which allows you to create a new actions asset. When you create these with the Player Input inspector's __Create Actions__ button, the Input System creates a default set of Actions. However, the Player Input component places no restrictions on the arrangement of Actions.

### Enabling and disabling Actions

The Player Input component automatically handles enabling and disabling Actions, and also handles installing [callbacks](set-callbacks-on-actions.md) on the Actions. When several active Player Input components use the same action asset, each component after the first works with its own [private copy of the actions](local-multiplayer-scenarios.md). For this reason, don't use `InputSystem.actions` in input code for a Player Input component. `InputSystem.actions` refers to the project-wide asset, not the copy used by that component.

A single Player Input component doesn't make a copy. It uses the asset directly. If that asset is the project-wide asset, the component shares it with `InputSystem.actions`, and the Input System enables every action map in it, including maps that the component doesn't use. Actions in those maps keep responding to input, even after the component switches to a different action map.

If you use the project-wide asset with a single Player Input component, disable the action maps that the component doesn't use in `Start`. If a UI Input Module also uses the project-wide asset, keep its **UI** action map enabled. For example:

[!code-cs[manualEnableSingleton](../DocCodeSamples.Tests/ConfigureUnityEvents.cs#manualEnableSingleton)]

When first enabled, the Player Input component enables all Actions from the the [`Default Action Map`](xref:UnityEngine.InputSystem.PlayerInput). If no default Action Map exists, the Player Input component does not enable any Actions. To manually enable Actions, you can call [`Enable`](xref:UnityEngine.InputSystem.InputActionMap) and [`Disable`](xref:UnityEngine.InputSystem.InputActionMap) on the action maps or Actions, like you would do [without `PlayerInput`](actions.md). To check which Action Map is currently enabled, or to switch to a different one, use the  [`PlayerInput.currentActionMap`](xref:UnityEngine.InputSystem.PlayerInput) property. To switch actions maps with an action map name, you can also call [`PlayerInput.SwitchCurrentActionMap`](xref:UnityEngine.InputSystem.PlayerInput).

To disable a player's input, call [`PlayerInput.DeactivateInput`](xref:UnityEngine.InputSystem.PlayerInput). To re-enable it, call [`PlayerInput.ActivateInput`](xref:UnityEngine.InputSystem.PlayerInput). The latter enables the default Action Map, if it exists.

When `PlayerInput` is disabled, it automatically disables the currently active Action Map ([`PlayerInput.currentActionMap`](xref:UnityEngine.InputSystem.PlayerInput)) and disassociate any Devices paired to the player.

See the [notification behaviors](select-notification-behavior.md) section below for how to be notified when player triggers an Action.

## When using **Send Messages** or **Broadcast Messages**

When the [notification behavior](select-notification-behavior.md) of `PlayerInput` is set to **Send Messages** or **Broadcast Messages**, you can set your app to respond to Actions by defining methods in components like so:

[!code-cs[sendMessages](../DocCodeSamples.Tests/ConfigureUnityEvents.cs#sendMessages)]

The component must be on the same `GameObject` if you are using `Send Messages`, or on the same or any child `GameObject` if you are using `Broadcast Messages`.

## When using **Invoke Unity Events**

When the [notification behavior](select-notification-behavior.md) of `PlayerInput` is set to `Invoke Unity Events`, each Action has to be routed to a target method. The methods have the same format as the [`started`, `performed`, and `canceled` callbacks](set-callbacks-on-actions.md#action-callbacks) on [`InputAction`](xref:UnityEngine.InputSystem.InputAction).

To connect actions to methods with Unity events:

1. Create a script with a public method for each action, and attach the script to a GameObject.
1. In the Player Input component, set **Behavior** to **Invoke Unity Events**.
1. Expand **Events**, then expand the action map, such as **Player**.
1. For each action, select **Add** (**+**), assign the GameObject that has your script, and select the method, such as **OnMove**.

![The Player Input component in the Inspector window, with the Move and Jump actions connected to the OnMove and OnJump methods through Unity Events.](./Images/PlayerInputWithGameplayEvents.png)

The following example script has methods that you can connect to actions:

[!code-cs[invokeUnityEvents](../DocCodeSamples.Tests/ConfigureUnityEvents.cs#invokeUnityEvents)]
