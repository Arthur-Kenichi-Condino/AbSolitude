---
uid: input-system-poll-actions
---

# Polling actions

Polling actions is one of the two main [ways to respond to actions](about-responding-to-input.md) using the recommended workflow.

Polling refers to the act of repeatedly checking the status or value of an action. This is in contrast to using callbacks which are only triggered when an action is performed.

The code required to poll an action depends on the [action type](action-type-reference.md), and whether you want to read the action's values or use the [interaction state](Interactions.md) instead.

## Poll value-type actions

To poll an action whose type is **Value** or **Pass-through**, use:

- [`ReadValue<>()`](xref:UnityEngine.InputSystem.InputAction)

You must use the corresponding type that matches the action's [control type's](action-and-control-types.md) value. For example, `ReadValue<Vector2>()` for a 2D axis.

## Poll button-type actions

To poll an action whose type is **Button**, use:

- [`IsPressed()`](xref:UnityEngine.InputSystem.InputAction)
- [`WasPressedThisFrame()`](xref:UnityEngine.InputSystem.InputAction)
- [`WasReleasedThisFrame()`](xref:UnityEngine.InputSystem.InputAction)

Buttons have no applicable value other than whether they are pressed or released.

## Poll using interaction phases

Actions have [interaction phases](introduction-interactions.md) which can be either `Waiting`, `Started`, `Performed` or `Canceled`. The interaction phase changes depending on the action's [interaction type](built-in-interactions.md), if one is assigned, or the [default interaction](default-interactions.md) otherwise. You can poll an action's interaction phase using the following methods:

- [`phase`](xref:UnityEngine.InputSystem.InputAction)
- [`WasPerformedThisFrame()`](xref:UnityEngine.InputSystem.InputAction)
- [`WasCompletedThisFrame()`](xref:UnityEngine.InputSystem.InputAction)

> [!NOTE]
> These methods tell you whether something happened at least once in the current frame, not how many times. If an action is performed more than once in a frame, `WasPerformedThisFrame` returns `true`, and keeps returning `true` every time you call it until the next input update. If you call it from more than one place in a frame, such as both `Update` and `LateUpdate`, each call returns `true`. To respond to each change exactly once, [set callbacks on the action](set-callbacks-on-actions.md#respond-to-every-change-in-a-frame) instead.

## Examples

### Polling actions example with a 2D axis and a button action
This example shows polling two actions in `Update`.

The `Move` action is a value-type, and the `Jump` action is a button-type.

[!code-cs[pollValueAndButtonActions](../DocCodeSamples.Tests/UsingActionsWorkflowFullExample.cs)]

### Polling actions example using interaction phase


This example uses the Interact action from the [default actions](default-actions.md), which has a [Hold](built-in-interactions.md#hold) interaction to make it perform only after the bound control is held for a period of time (for example, 0.4s):

[!code-cs[pollInteractionPhase](../DocCodeSamples.Tests/PollingActionsInteractionPhase.cs)]


### Polling button actions example

This example uses three actions called Shield, Teleport, and Submit (which are not included in the [default actions](default-actions.md)):

[!code-cs[pollButtonActions](../DocCodeSamples.Tests/PollingActionsButtons.cs)]
