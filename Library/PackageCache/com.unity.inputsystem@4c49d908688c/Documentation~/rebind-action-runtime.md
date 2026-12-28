---
uid: input-system-rebind-at-runtime
---

# Rebind an action at runtime

Let users choose their own controls for an action while your application is running.

Interactive rebinding lets the users of your application change which control triggers an action, for example to move the jump action to a different key. This page explains how the rebinding operation works, how to rebind one binding of an action, and how to change the operation's default settings.

> [!NOTE]
> To download a sample project that demonstrates how to set up a rebinding user interface with Input System APIs, open the **Package Manager** window, select the Input System package, and import the **Rebinding UI** sample.

## How interactive rebinding works

An interactive rebind uses an [`InputActionRebindingExtensions.RebindingOperation`](xref:UnityEngine.InputSystem.InputActionRebindingExtensions.RebindingOperation) instance. When the operation starts, it listens for input from all devices and accepts only controls that match the action's expected control type. If the target binding belongs to control schemes, the operation also accepts only controls on the devices that those control schemes require. If the user actuates more than one matching control, the operation chooses the control with the highest [magnitude](control-actuation.md).

The operation then sets the path of that control as the [`InputBinding.overridePath`](xref:UnityEngine.InputSystem.InputBinding) of the target binding. The original path stays in `InputBinding.path`, so you can [restore the original bindings](restore-original-bindings.md) later. If you don't specify a target binding, the operation overrides every binding on the action.

## Rebind one binding of an action

To let the user choose a new control for one binding of an action:

1. Use [`GetBindingIndex`](xref:UnityEngine.InputSystem.InputActionRebindingExtensions) to find the index of the binding to rebind. For more information, refer to [Look up bindings](look-up-bindings.md).
1. Use [`InputAction.Disable`](xref:UnityEngine.InputSystem.InputAction) to disable the action. If the action is enabled, `PerformInteractiveRebinding` throws an `InvalidOperationException`.
1. Use [`PerformInteractiveRebinding`](xref:UnityEngine.InputSystem.InputActionRebindingExtensions) to create a rebinding operation, and pass it the binding index.
1. Optionally, change the operation's settings. For more information, refer to [Change the default settings](#change-the-default-settings).
1. Use `OnComplete` and `OnCancel` to dispose of the operation and enable the action again when the rebind ends. Disposing of the operation frees its unmanaged memory.
1. Use `Start` to begin listening for input.
1. Use `Cancel` to cancel the operation if your interface closes before the rebind ends, for example in `OnDisable`. Otherwise, the operation keeps listening, and later input can rebind the action.

> [!IMPORTANT]
> You can't rebind a composite binding directly, such as a 2D vector composite for movement. If you pass the index of a composite binding, `PerformInteractiveRebinding` throws an `InvalidOperationException`. The action stays disabled, so enable it again after you handle the exception. Instead, rebind each part binding of the composite, such as its up, down, left, and right parts.

The following example script rebinds one binding of an action when the user selects a Unity UI button. Unity requires the file name of a script to match its class name, so save the script as `InteractiveRebinding.cs`.

[!code-cs[startRebind](../DocCodeSamples.Tests/InteractiveRebinding.cs#startRebind)]

To use the example script:

1. Add the script to a GameObject in your scene, such as the button that starts the rebind.
1. In the **Inspector** window, set **Action Reference** to the action to rebind.
1. Set **Binding Index** to the index of the binding in the action's list of bindings, counting from 0. A composite binding and each of its parts count as separate entries.
1. In the **Button** component of the button, under **On Click**, select **Add** (**+**) to add an event entry.
1. Drag the GameObject that has the script into the object field of the new entry.
1. In the function dropdown of the entry, select **InteractiveRebinding** > **StartRebind ()**.
1. Enter Play mode, select the button, and then actuate the control you want to bind.

When the user actuates a matching control, the operation overrides only the binding at **Binding Index**. The `OnComplete` callback then disposes of the operation and enables the action again. If the GameObject is disabled or destroyed while the rebind waits for input, `OnDisable` cancels the rebind.

If you use UI Toolkit instead of Unity UI, call `StartRebind` from the `clicked` event of the button.

## Change the default settings

`PerformInteractiveRebinding` gives the operation default settings that suit most rebinding interfaces. Change these settings when they don't match how your users rebind, for example to accept only gamepad controls, or to let users cancel with a gamepad button instead of a key.

The following table lists the operation's settings, their default values, and the methods that change them.

| **Setting** | **Default** | **Method** |
| --- | --- | --- |
| Accepted control type | The action's expected control type. | `WithExpectedControlType` |
| Accepted controls | Controls on any device. If the target binding belongs to control schemes, only controls on the devices that those control schemes require. | `WithControlsHavingToMatchPath` |
| Excluded controls | Pointer and touch position and delta, and mouse click count, so that operating your interface doesn't rebind the action. | `WithControlsExcluding` |
| Cancel control | The **Escape** key, unless the action expects a button. | `WithCancelingThrough` |
| Suppressed input | Input that the operation matches doesn't trigger other actions. The device state still updates, so code that reads the device directly, such as `Keyboard.current.kKey.isPressed`, still detects the input. | `WithMatchingEventsBeingSuppressed` |
| Target bindings | The binding at the index you pass. If you don't pass an index, every binding on the action. | `WithTargetBinding`, `WithBindingGroup`, or `WithBindingMask` |

For all the methods that configure the operation, refer to the [`InputActionRebindingExtensions.RebindingOperation`](xref:UnityEngine.InputSystem.InputActionRebindingExtensions.RebindingOperation) API reference.

## Additional resources

- [User rebinding at runtime](user-rebinding-runtime.md)
- [Look up bindings](look-up-bindings.md)
- [Save and load rebinds](save-load-rebinds.md)
- [Restore original bindings](restore-original-bindings.md)
- [Display bindings to users](display-bindings.md)
