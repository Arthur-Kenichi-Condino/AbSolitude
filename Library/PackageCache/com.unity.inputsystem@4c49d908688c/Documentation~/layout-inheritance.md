---
uid: input-system-layout-inheritance
---

# Derive a layout from an existing layout

Reuse the controls of an existing layout, such as `Gamepad`, and add or change only the controls that you need.

When you derive a layout, the Input System merges your layout on top of the base layout. You can derive a layout in C#, in JSON, or with the layout builder.

After you register a derived layout, you can create a device from it with [`InputSystem.AddDevice`](xref:UnityEngine.InputSystem.InputSystem.AddDevice*).

> [!TIP]
> To change an existing layout without creating a new one, use a [layout override](override-layout-definitions.md) instead.

## How the Input System merges layouts

When the Input System creates a device from a derived layout, it merges the derived layout with its base layout as follows:

* The derived layout has all the controls of the base layout, plus any controls that the derived layout adds.
* If the derived layout has a control with the same name as a control in the base layout, the Input System merges the two controls. Settings from the derived control replace settings from the base control. Any settings that the derived control doesn't set keep the values of the base control. The exceptions are the `noisy`, `dontReset`, and `synthetic` settings: a derived control can turn them on, but can't turn them off.
* In a control, lists such as processors, parameters, and usages replace the list of the base control instead of adding to it. At the layout level, the Input System combines the common usages of the derived layout with those of the base layout.
* If the derived layout doesn't set a state format or a display name, it uses the ones from the base layout.

> [!NOTE]
> The sticks of the `Gamepad` layout have a `stickDeadzone` processor. If you set processors on a stick in a derived layout, they replace the existing processor. Include `stickDeadzone` in your processor list if you want to keep it.

## Derive a layout in a C# script

To derive a layout in C#:

1. Derive your device class from the class of the base device. The base layout is the layout of the base class:

    [!code-cs[deriveClass](../DocCodeSamples.Tests/LayoutInheritance.cs#deriveClass)]

1. Register your class with [`InputSystem.RegisterLayout`](xref:UnityEngine.InputSystem.InputSystem.RegisterLayout*):

    [!code-cs[registerClass](../DocCodeSamples.Tests/LayoutInheritance.cs#registerClass)]

## Derive a layout in JSON

To derive a layout in JSON:

1. In the root node of your layout, set the `extend` property to the name of the base layout. The following layout derives from `Gamepad` and changes the deadzone of both sticks:

    [!code-json[myGamepadDeadzoneLayout](../DocCodeSamples.Tests/MyGamepadDeadzoneLayout.json)]

1. Register the layout with [`InputSystem.RegisterLayout`](xref:UnityEngine.InputSystem.InputSystem.RegisterLayout*):

    [!code-cs[registerJson](../DocCodeSamples.Tests/LayoutInheritance.cs#registerJson)]

## Derive a layout with the layout builder

To derive a layout with the [`InputControlLayout.Builder`](xref:UnityEngine.InputSystem.Layouts.InputControlLayout.Builder) API:

1. Call [`Extend`](xref:UnityEngine.InputSystem.Layouts.InputControlLayout.Builder.Extend(System.String)) with the name of the base layout, then add or change controls.
1. Register the layout with [`InputSystem.RegisterLayoutBuilder`](xref:UnityEngine.InputSystem.InputSystem.RegisterLayoutBuilder*), and pass the name of the base layout as the `baseLayout` argument.

The following example derives a layout from `Gamepad`, changes the deadzone of the left stick, registers the layout, and creates a device from it:

[!code-cs[deriveWithBuilder](../DocCodeSamples.Tests/LayoutInheritance.cs#deriveWithBuilder)]

## Additional resources

* [Override layout definitions](override-layout-definitions.md)
* [Add a layout from C#](add-layout-from-cs.md)
* [Add a layout from JSON](add-layout-from-json.md)
* [Add a layout using Layout Builder](add-layout-using-layout-builder.md)
* [Control items](control-items.md)
