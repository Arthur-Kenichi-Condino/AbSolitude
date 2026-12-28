---
uid: input-system-add-change-erase-bindings-code
---

# Add, change, and erase bindings in code

Add bindings to actions, change their properties, erase them, and assign them to control schemes from your scripts.

For a list of the properties of a binding, refer to [Binding properties](#binding-properties).

The examples on this page use the following variables:

- `playerInput`: a [`PlayerInput`](player-input-component.md) component.
- `action`: an [`InputAction`](xref:UnityEngine.InputSystem.InputAction).
- `asset`: the [`InputActionAsset`](xref:UnityEngine.InputSystem.InputActionAsset) that contains the action.

## Add bindings

To add a binding to an action, call [`AddBinding`](xref:UnityEngine.InputSystem.InputActionSetupExtensions):

```CSharp
// Add a binding for the left mouse button to the "fire" action.
playerInput.actions["fire"].AddBinding("<Mouse>/leftButton");
```

To add a composite binding, use `AddCompositeBinding`. For more information, refer to [Add composite bindings in code](add-composite-bindings-code.md).

## Change bindings

To change an existing binding, call [`ChangeBinding`](xref:UnityEngine.InputSystem.InputActionSetupExtensions) to get a [binding accessor](xref:UnityEngine.InputSystem.InputActionSetupExtensions.BindingSyntax), then use the accessor's methods to change the binding's properties. These changes modify the binding itself. To change a binding temporarily, [apply a binding override](apply-binding-overrides-code.md) instead.

```CSharp
// Get an accessor for the second binding of the "fire" action.
var accessor = playerInput.actions["fire"].ChangeBinding(1);

// Change the binding's path to the space key.
accessor.WithPath("<Keyboard>/space");

// You can also get an accessor through the action map, which holds the bindings
// of all its actions. This gets the third binding in the "gameplay" map.
accessor = playerInput.actions.FindActionMap("gameplay").ChangeBinding(2);
```

To move the accessor to another binding, call [`PreviousBinding`](xref:UnityEngine.InputSystem.InputActionSetupExtensions.BindingSyntax) or [`NextBinding`](xref:UnityEngine.InputSystem.InputActionSetupExtensions.BindingSyntax):

```CSharp
// Move the accessor to the previous binding.
accessor = accessor.PreviousBinding();

// Move the accessor to the next binding.
accessor = accessor.NextBinding();
```

To find a binding by its name instead of its index, pass the name to `ChangeBinding`. To find a composite binding by its name or its composite type, call `ChangeCompositeBinding`:

```CSharp
// Get the binding named "WASD" on the "move" action.
accessor = playerInput.actions["move"].ChangeBinding("WASD");

// Get the 2D vector composite binding on the "move" action.
accessor = playerInput.actions["move"].ChangeCompositeBinding("2DVector");
```

## Erase bindings

Call [`Erase`](xref:UnityEngine.InputSystem.InputActionSetupExtensions.BindingSyntax) on a binding's accessor to erase the binding. When you erase a composite binding, the Input System also erases its parts. To erase a binding:

```CSharp
// Erase the first binding of the "fire" action.
playerInput.actions["fire"].ChangeBinding(0).Erase();

// Erase the 2D vector composite binding of the "move" action, and its parts.
playerInput.actions["move"].ChangeCompositeBinding("2DVector").Erase();

// Erase a composite binding by its name.
playerInput.actions["move"].ChangeCompositeBinding("WASD").Erase();

// Erase the first binding in the "gameplay" action map.
playerInput.actions.FindActionMap("gameplay").ChangeBinding(0).Erase();
```

## Assign bindings to control schemes

[Control schemes](control-schemes.md) group bindings by the type of device they use, so that you can enable or disable each group. For example, you can enable all keyboard and mouse bindings when the user presses a key or moves the mouse.

A control scheme uses the binding groups in [`InputBinding.groups`](xref:UnityEngine.InputSystem.InputBinding.groups). To put a binding in a group, pass the group when you add the binding. To use only the bindings in some groups, set a binding mask on the action map or asset with [`InputActionMap.bindingMask`](xref:UnityEngine.InputSystem.InputActionMap.bindingMask) or [`InputActionAsset.bindingMask`](xref:UnityEngine.InputSystem.InputActionAsset.bindingMask).

To assign bindings to control schemes:

```CSharp
// Add one binding for each control scheme.
action.AddBinding("<Gamepad>/buttonSouth", groups: "Gamepad");
action.AddBinding("<Keyboard>/space", groups: "Keyboard&Mouse");

// Use only the bindings in the "Gamepad" group.
asset.bindingMask = InputBinding.MaskByGroup("Gamepad");
```

The [`PlayerInput`](player-input-component.md) component uses binding masks to enable the control scheme that matches the device of a [user](user-management.md) who joins.

## Binding properties

Each [`InputBinding`](xref:UnityEngine.InputSystem.InputBinding) has the following properties.

| **Property** | **Description** | **Example** |
| :--- | :--- | :--- |
| [`path`](xref:UnityEngine.InputSystem.InputBinding.path) | The [control path](control-paths.md) that identifies the controls the action receives input from. | `"<Gamepad>/leftStick"` |
| [`overridePath`](xref:UnityEngine.InputSystem.InputBinding.overridePath) | A control path that replaces `path` without changing it. The Input System doesn't save `overridePath`, so you can use it to change a binding temporarily. If `overridePath` isn't `null`, it takes effect instead of `path`. To get the path that's in effect, read [`effectivePath`](xref:UnityEngine.InputSystem.InputBinding.effectivePath). | `"<Gamepad>/rightStick"` |
| [`action`](xref:UnityEngine.InputSystem.InputBinding.action) | The name or ID of the action that the binding triggers. It can be `null` or empty, for example, on a [composite binding](composite-bindings.md). Not case-sensitive. | `"fire"` |
| [`groups`](xref:UnityEngine.InputSystem.InputBinding.groups) | A semicolon-separated list of the binding groups the binding belongs to. It can be `null` or empty. Binding groups can be anything, but they're mostly used for [control schemes](#assign-bindings-to-control-schemes). Not case-sensitive. | `"Keyboard&Mouse;Gamepad"` |
| [`interactions`](xref:UnityEngine.InputSystem.InputBinding.interactions) | A comma-separated list of [interactions](Interactions.md) to apply to input on this binding. The Input System adds any interactions on the action to this list. Not case-sensitive. | `"slowTap,hold(duration=0.75)"` |
| [`processors`](xref:UnityEngine.InputSystem.InputBinding.processors) | A comma-separated list of [processors](Processors.md) to apply to input on this binding. The Input System adds any processors on the action to this list. Not case-sensitive. | `"invert,axisDeadzone(min=0.1,max=0.95)"` |
| [`id`](xref:UnityEngine.InputSystem.InputBinding.id) | The unique ID of the binding. For example, use it to identify the binding when you save binding overrides in user settings. | N/A |
| [`name`](xref:UnityEngine.InputSystem.InputBinding.name) | The optional name of the binding. On the parts of a composite binding, the name identifies the part. | `"Positive"` |
| [`isComposite`](xref:UnityEngine.InputSystem.InputBinding.isComposite) | Whether the binding is a composite binding. | N/A |
| [`isPartOfComposite`](xref:UnityEngine.InputSystem.InputBinding.isPartOfComposite) | Whether the binding is a part of a composite binding. | N/A |

To get a flat list of the bindings for all the actions in an action map, use [`InputActionMap.bindings`](xref:UnityEngine.InputSystem.InputActionMap.bindings).

## Additional resources

- [Add composite bindings in code](add-composite-bindings-code.md)
- [Control paths](control-paths.md)
- [Control schemes](control-schemes.md)
- [Add, duplicate, or delete a binding](add-duplicate-delete-binding.md)
