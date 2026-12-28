---
uid: input-system-built-in-interactions
---

# Built-in interactions

Find the parameters and callback conditions of the built-in interactions you can use to control when an action triggers, such as on release, after a hold, or on a double tap.

The Input System package includes the following built-in interactions:

- [`PressInteraction`](xref:UnityEngine.InputSystem.Interactions.PressInteraction)
- [`HoldInteraction`](xref:UnityEngine.InputSystem.Interactions.HoldInteraction)
- [`TapInteraction`](xref:UnityEngine.InputSystem.Interactions.TapInteraction)
- [`SlowTapInteraction`](xref:UnityEngine.InputSystem.Interactions.SlowTapInteraction)
- [`MultiTapInteraction`](xref:UnityEngine.InputSystem.Interactions.MultiTapInteraction)

Each built-in interaction has its own parameters, and triggers the `started`, `performed`, and `canceled` callbacks under different conditions. To add an interaction, refer to [Apply interactions to actions](apply-interactions-actions.md) and [Apply interactions to bindings](apply-interactions-bindings.md). If you don't add an interaction to an action or its bindings, the Input System uses the [default interaction](default-interactions.md) for the action's type.

## Default parameter values

Some parameters, such as `pressPoint` and `duration`, use a project-wide default value from the Input System settings. The **Default value** column in each parameter table names the setting.

To use a different value for one action or binding, select the interaction in the **Input Actions Editor** window or the **Inspector** window, turn off **Default** next to the parameter, and enter the value.

To change the default value for every action and binding, go to **Edit** > **Project Settings** > **Input System Package** and change the setting. For more information, refer to [Default value properties](default-value-properties.md).

## Press and release points

The built-in interactions don't read a control's value directly. Instead, they compare the control's [actuation](control-actuation.md), which is how far the control is from its resting position, against `pressPoint`. For example, a stick's actuation is how far it's pushed from the center in any direction. As a result, you can use these interactions on any control that has an actuation, such as a stick or a trigger, not only on buttons.

For the press, tap, and multi-tap interactions, the release point is `pressPoint` multiplied by the **Button Release Threshold** setting. A control must drop below the release point before these interactions consider it released. The hold and slow tap interactions have no separate release point, and consider a control released when its actuation drops below `pressPoint`.

## Press

Use a `PressInteraction` to trigger an action when a control is pressed, released, or both, at a press point you choose. Use the `behavior` parameter to select whether the interaction triggers on press, release, or both.

The following table lists the `PressInteraction` parameters.

| **Parameter** | **UI label** | **Type** | **Description** | **Default value** |
| --- | --- | --- | --- | --- |
| `pressPoint` | **Press Point** | `float` | The amount of actuation a control requires before the Input System considers it pressed. | The **Default Button Press Point** setting |
| `behavior` | **Trigger Behavior** | [`PressBehavior`](xref:UnityEngine.InputSystem.Interactions.PressBehavior) | Whether the interaction triggers on press, on release, or on both. | `PressOnly` |

The following table lists when each callback occurs for each `behavior` value. The column headings are the `behavior` values.

| **Callback** | **`PressOnly`** | **`ReleaseOnly`** | **`PressAndRelease`** |
| --- | --- | --- | --- |
| `started` | Control actuation rises above 0, before it reaches `pressPoint`. Also occurs after `performed`, when actuation drops below the release point but stays above 0. | Control actuation rises above 0, before it reaches `pressPoint`. | Control actuation rises above 0, before it reaches `pressPoint`. |
| `performed` | Control actuation reaches `pressPoint`. The action stays performed until actuation drops below the release point. | Control actuation goes back below the release point after reaching `pressPoint`. | Control actuation reaches `pressPoint`, and again when it goes back below the release point. |
| `canceled` | Control actuation returns to 0, either before it reaches `pressPoint` or after release. | Control actuation returns to 0 before it reaches `pressPoint`, or immediately after `performed`. | Control actuation returns to 0, either before it reaches `pressPoint` or after release. |

For digital controls, such as gamepad buttons, `started` and `performed` occur in the same frame when the press behavior is Press Only or Press And Release.

## Hold

A `HoldInteraction` requires the user to hold a control for `duration` seconds before the Input System triggers the action.

The following table lists the `HoldInteraction` parameters.

| **Parameter** | **UI label** | **Type** | **Description** | **Default value** |
| --- | --- | --- | --- | --- |
| `duration` | **Hold Time** | `float` | The time, in seconds, that the user must hold the control for the interaction to register a hold. | The **Default Hold Time** setting |
| `pressPoint` | **Press Point** | `float` | The amount of actuation a control requires before the Input System considers it pressed. | The **Default Button Press Point** setting |

The following table lists when each callback occurs.

| **Callback** | **Occurs when** |
| --- | --- |
| `started` | Control actuation reaches `pressPoint`. |
| `performed` | Control actuation stays above 0 for `duration` after it reaches `pressPoint`. The action stays performed until actuation drops below `pressPoint`. |
| `canceled` | Control actuation returns to 0 before `duration`. Also occurs when actuation drops below `pressPoint` after `performed`. |

To display UI feedback when the user starts holding a button, use the `started` callback.

[!code-cs[holdFeedback](../DocCodeSamples.Tests/BuiltInInteractions.cs#holdFeedback)]

## Tap

A `TapInteraction` requires the user to press and release a control within `duration` seconds to trigger the action.

The following table lists the `TapInteraction` parameters.

| **Parameter** | **UI label** | **Type** | **Description** | **Default value** |
| --- | --- | --- | --- | --- |
| `duration` | **Max Tap Duration** | `float` | The maximum time, in seconds, between when the user presses and releases the control for the interaction to register a tap. If the user holds the control longer, the tap is canceled. | The **Default Tap Time** setting |
| `pressPoint` | **Press Point** | `float` | The amount of actuation a control requires before the Input System considers it pressed. | The **Default Button Press Point** setting |

The following table lists when each callback occurs.

| **Callback** | **Occurs when** |
| --- | --- |
| `started` | Control actuation reaches `pressPoint`. |
| `performed` | Control actuation goes back below the release point within `duration`. |
| `canceled` | Control actuation doesn't go back below the release point within `duration`. This occurs as soon as `duration` passes, even if the user is still holding the control. |

## Slow tap

A `SlowTapInteraction` requires the user to press and hold a control for a minimum duration of `duration` seconds, and then release it, to trigger the action. In the Unity Editor, this interaction appears as **Long Tap**.

The following table lists the `SlowTapInteraction` parameters.

| **Parameter** | **UI label** | **Type** | **Description** | **Default value** |
| --- | --- | --- | --- | --- |
| `duration` | **Min Tap Duration** | `float` | The minimum time, in seconds, that the user must hold the control for the interaction to register a slow tap. If the user releases the control sooner, the slow tap is canceled. | The **Default Slow Tap Time** setting |
| `pressPoint` | **Press Point** | `float` | The amount of actuation a control requires before the Input System considers it pressed. | The **Default Button Press Point** setting |

The following table lists when each callback occurs.

| **Callback** | **Occurs when** |
| --- | --- |
| `started` | Control actuation reaches `pressPoint`. |
| `performed` | Control actuation goes back below `pressPoint` after `duration`. |
| `canceled` | Control actuation goes back below `pressPoint` before `duration`, which means the tap was too fast. |

## Multi-tap

Use a `MultiTapInteraction` to detect double-click or multi-click gestures. For the interaction to trigger, the user must press a control and release it within `tapTime` seconds, repeating the press-and-release process `tapCount` times. There can't be more than `tapDelay` seconds between taps.

The following table lists the `MultiTapInteraction` parameters.

| **Parameter** | **UI label** | **Type** | **Description** | **Default value** |
| --- | --- | --- | --- | --- |
| `tapTime` | **Max Tap Duration** | `float` | The maximum time, in seconds, that the user can hold the control for each tap. If the user holds the control longer, the multi-tap is canceled. | The **Default Tap Time** setting |
| `tapDelay` | **Max Tap Spacing** | `float` | The maximum time, in seconds, between taps. If the next tap takes longer, the multi-tap is canceled. | The **MultiTap Delay Time** setting |
| `tapCount` | **Tap Count** | `int` | The number of taps the user must make in a row. For example, `2` is a double tap. | `2` |
| `pressPoint` | **Press Point** | `float` | The amount of actuation a control requires before the Input System considers it pressed. | The **Default Button Press Point** setting |

The following table lists when each callback occurs.

| **Callback** | **Occurs when** |
| --- | --- |
| `started` | Control actuation reaches `pressPoint`. |
| `performed` | Control actuation goes back below the release point for the `tapCount`th time, with each tap no longer than `tapTime` and each gap no longer than `tapDelay`. |
| `canceled` | The taps are too far apart (control actuation doesn't go back above `pressPoint` within `tapDelay` seconds) or too long (control actuation doesn't go back below the release point within `tapTime` seconds). |

## Additional resources

- [Interactions](Interactions.md)
- [Write custom interactions](write-custom-interactions.md)
- [Bindings](bindings.md)
