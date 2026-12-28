---
uid: input-system-default-value-properties
---

# Default value properties

Customize the default values that processors and interactions use when you don't set a value on them, such as how far the user must press a trigger before it counts as pressed.

To find these properties, go to **Edit** > **Project Settings** > **Input System Package**.

| **Property** | **Description** |
| --- | --- |
| **Default Deadzone Min** | Sets the default minimum value for [Stick Deadzone](built-in-processors.md) and [Axis Deadzone](built-in-processors.md) processors that don't set a `min` value. The default is `0.125`. |
| **Default Deadzone Max** | Sets the default maximum value for [Stick Deadzone](built-in-processors.md) and [Axis Deadzone](built-in-processors.md) processors that don't set a `max` value. The default is `0.925`. |
| **Default Button Press Point** | Sets the default [press point](xref:UnityEngine.InputSystem.Controls.ButtonControl) for [button controls](xref:UnityEngine.InputSystem.Controls.ButtonControl) and for [interactions](Interactions.md). For buttons with analog physical inputs, such as the triggers on a gamepad, this is how far the user must press the button for the Input System to consider it pressed. The default is `0.5`. |
| **Button Release Threshold** | Sets the percentage of the press point at which the Input System considers a button released again. At `1`, the release point is the same as the press point. At `0`, the user must release the button fully before they can press it again. The default is `0.75`.<br/><br/>Because the threshold is a percentage, it also applies to custom press points, such as the press point of a [Press interaction](built-in-interactions.md#press). |
| **Default Tap Time** | Sets the default duration, in seconds, for [tap](built-in-interactions.md#tap) and [multi-tap](built-in-interactions.md#multi-tap) interactions. Touchscreen devices also use it to tell taps apart from new touches. The default is `0.2`. |
| **Default Slow Tap Time** | Sets the default duration, in seconds, for [slow tap](built-in-interactions.md#slow-tap) interactions. The default is `0.5`. |
| **Default Hold Time** | Sets the default duration, in seconds, for [hold](built-in-interactions.md#hold) interactions. The default is `0.4`. |
| **Tap Radius** | Sets the maximum distance between two finger taps on a touchscreen for the Input System to consider them taps of the same touch, rather than a new touch. The default is `5`. |
| **MultiTap Delay Time** | Sets the default delay, in seconds, between taps for [multi-tap](built-in-interactions.md#multi-tap) interactions. Touchscreen devices also use it to count multiple taps. For more information, refer to [`TouchControl.tapCount`](xref:UnityEngine.InputSystem.Controls.TouchControl). The default is `0.75`. |
