---
uid: input-system-display-bindings
---

# Display bindings to users

Show users the control that an action is bound to, as text or as an icon, so that they always see their current controls.

Display bindings to users in rebinding menus and in on-screen hints, such as a prompt to press a button, while the application is running. Binding display strings and icons reflect any active rebinds, so they always match the controls that the user has set.

> [!NOTE]
> To download a sample project that displays bindings as text and as gamepad icons in a rebinding menu, open the **Package Manager** window, select the Input System package, and import the **Rebinding UI** sample.

## Display a binding to users as text

To get a display string for an action, use [`InputActionRebindingExtensions.GetBindingDisplayString`](xref:UnityEngine.InputSystem.InputActionRebindingExtensions), which is an extension method for [`InputAction`](xref:UnityEngine.InputSystem.InputAction).

To display a binding as text:

1. Call `GetBindingDisplayString` on the action in one of the following ways:

    - To display all the active bindings of the action, call it with no arguments.
    - To display one binding, pass the index of the binding in `InputAction.bindings`.
    - To display the binding for a control scheme or other binding group, use `GetBindingIndex` with a binding mask, such as `InputBinding.MaskByGroup("Gamepad")`, to find the index of the binding, then pass the index.
1. Assign the returned string to a text element in your UI.

The following example shows each of these ways. Add the code to any script that has references to the action and to the UI element that displays it. In the example, `action` is the `InputAction` to display, and `rebindButton` is a UI button in your scene that has a `Text` child:

[!code-cs[displayAsText](../DocCodeSamples.Tests/DisplayBindings.cs#displayAsText)]

The text element displays the controls that the action is bound to. For example, for an action that's bound to the gamepad A button and the left mouse button, the display string for the whole action is `A | LMB`.

## Display a binding to users as an icon

To display a binding as an icon:

1. Call `GetBindingDisplayString(bindingIndex, out deviceLayoutName, out controlPath)`. In addition to the display string, this overload returns the name of the device layout and the path of the control on the device, such as `Gamepad` and `buttonSouth`.
1. Choose an icon for the control. Use [`InputSystem.IsFirstLayoutBasedOnSecond`](xref:UnityEngine.InputSystem.InputSystem) to check which type of device the layout belongs to, such as `Gamepad` or `DualShockGamepad`. Then compare the control path with the paths of the controls that you have icons for, such as `buttonSouth` or `dpad/up`.
1. If you have an icon for the control, display the icon. Otherwise, display the string.

In the following example, `aButtonIcon` and `dpadUpIcon` are `Sprite` assets that you provide, `label` is the `Text` element that displays the binding string, and `iconImage` is a separate `Image` element that displays the icon, such as a child of your rebind button. Don't use the button's own `Image` component for `iconImage`, because the example deactivates the icon element when it displays text. As in the previous example, add the code to any script that has references to these objects:

[!code-cs[displayAsIcon](../DocCodeSamples.Tests/DisplayBindings.cs#displayAsIcon)]

The button displays an icon for each gamepad control that you provide an icon for, and the display string for all other controls.

## Display a binding or control path without an action

If you have an `InputBinding` or a control path string instead of an action, you can still get a display string:

- To display an [`InputBinding`](xref:UnityEngine.InputSystem.InputBinding), use `InputBinding.ToDisplayString`. It uses the binding override if there is one. For a composite binding, it returns an empty string, so use `GetBindingDisplayString` on the action instead. To reflect the current keyboard layout, pass the control that the binding resolves to as the `control` argument.
- To display a control path, use [`InputControlPath.ToHumanReadableString`](xref:UnityEngine.InputSystem.InputControlPath). To display the current path of a rebound binding, pass the binding's `effectivePath`, which returns `overridePath` if set, or otherwise returns `path`.

## Update the display when bindings change

The controls that a binding resolves to can change at any time. For example, they change when the user rebinds an action, connects a different device, or switches the keyboard layout. A keyboard layout change also changes the display string of each key on the [`Keyboard`](xref:UnityEngine.InputSystem.Keyboard).

To update the display when bindings change, create a MonoBehaviour script that has references to the action and to the UI element that displays its bindings. In the script:

1. In `OnEnable`, subscribe to [`InputSystem.onActionChange`](xref:UnityEngine.InputSystem.InputSystem), then display the current binding.
1. In your `onActionChange` callback, when the change is `InputActionChange.BoundControlsChanged`, get the display string again and update your UI.
1. In `OnDisable`, unsubscribe from `InputSystem.onActionChange`.

The following example script displays the bindings of an action in a `Text` element, and updates the text whenever the controls that the action is bound to change. Unity requires the file name of a script to match its class name, so save the script as `BindingDisplayLabel.cs`. To use it, add it to any GameObject in your scene, such as the text element itself, then in the **Inspector** window, set **Action Reference** to the action to display and **Label** to the `Text` element.

[!code-cs[updateDisplay](../DocCodeSamples.Tests/BindingDisplayLabel.cs#updateDisplay)]

## Additional resources

- [User rebinding at runtime](user-rebinding-runtime.md)
- [Rebind an action at runtime](rebind-action-runtime.md)
- [Look up bindings](look-up-bindings.md)
- [Find the device a user is using](find-active-device.md)
- [Bindings](bindings.md)
