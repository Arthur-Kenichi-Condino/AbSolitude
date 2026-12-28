---
uid: input-system-read-devices-directly
---

# Read devices directly

Read the state of a device's controls directly in code, for example to check whether the user pressed a key or button this frame.

Reading devices directly bypasses Input System features such as [actions](Actions.md) and [bindings](bindings.md), so use it only when you need a quick, simple check of a control's state, such as in a prototype or a small script.

To read a device directly, [get a reference to the device](#get-a-reference-to-a-device), [identify the property for the control](#identify-the-control-property-on-the-device) you want to read, and then [read the value from the control](#read-the-value-from-the-control), usually in your `Update` method.

## Get a reference to a device

To get a reference to a device, use one of the following approaches:

- [Get the current device of a specific type](#get-the-current-device-of-a-specific-type)
- [Check through all connected devices](#check-through-all-connected-devices)

### Get the current device of a specific type

Each device class, such as [`Gamepad`](xref:UnityEngine.InputSystem.Gamepad) or [`Keyboard`](xref:UnityEngine.InputSystem.Keyboard), has a static `current` property that returns the device of that type that the user used or connected most recently. For example, [`Gamepad.current`](xref:UnityEngine.InputSystem.Gamepad.current) returns the most recently used gamepad. If that device disconnects, the property returns another connected device of that type, if there is one. If no device of that type is connected, the property is `null`, so check for `null` before you use it.

Use the most general type that has the controls you need. For example:

- `Gamepad.current` returns any type of gamepad, including specialized types such as `DualShockGamepad`.
- [`Pointer.current`](xref:UnityEngine.InputSystem.Pointer.current) returns whichever mouse, pen, or touchscreen the user used most recently.

To support only one specific model, use that model's own type instead, such as `DualShockGamepad.current`.

For the list of device types, refer to [Supported devices reference](supported-devices-reference.md).

### Check through all connected devices

Use this approach when you need a specific device or every device, rather than the one the user used most recently. For example, use it to give each player in a local multiplayer game their own gamepad, or to list the connected controllers in a settings menu.

To check through all connected devices, loop through [`InputSystem.devices`](xref:UnityEngine.InputSystem.InputSystem.devices) and check each device's type, for example with `device is Gamepad`. To get only gamepads or only joysticks, use [`Gamepad.all`](xref:UnityEngine.InputSystem.Gamepad.all) or [`Joystick.all`](xref:UnityEngine.InputSystem.Joystick.all) instead.

For a code example, refer to [Discover all connected devices](query-gamepads.md#discover-all-connected-devices).

## Identify the control property on the device

To read a button, stick, or key, you need the name of the property that represents it on the device class, such as `buttonSouth` for the bottom face button of a gamepad. Property names describe the control's position or function, not the label printed on it. For example, the **A** button on an Xbox controller and the **Cross** button on a PlayStation controller are both `buttonSouth`.

Each type of device has its own set of [controls](controls.md), defined by its [layout](Layouts.md), and each control has a property on the device class.

To find the control property that you need:

1. Open the API documentation for your device type. For example, refer to the [`Gamepad` class API documentation](xref:UnityEngine.InputSystem.Gamepad).
1. Find the property that corresponds to the control, and note its type, such as `ButtonControl` or `StickControl`.

You now have the property to read, such as `Gamepad.current.buttonSouth`, and its control type, which determines how you [read the value from the control](#read-the-value-from-the-control).

## Read the value from the control

When you have a reference to the device and know the control property to read, use the API that matches the [control's type](control-types-reference.md) to read the value from your code:

- For value type controls, use `ReadValue`, which returns a value of the control's type.
- For button type controls, use `isPressed`, `wasPressedThisFrame`, or `wasReleasedThisFrame`.

## Read a key, button, and stick in a script

The following script combines the previous steps. It gets the devices with `Keyboard.current` and `Gamepad.current`, uses the `spaceKey`, `rightTrigger`, and `leftStick` control properties, and reads their values with `wasPressedThisFrame` and `ReadValue`.

To try the script:

1. Create a C# script named `MyPlayerScript` with the following code:

    [!code-cs[readGamepadDirectly](../DocCodeSamples.Tests/UsingDirectWorkflow.cs)]

1. Add the script to a GameObject in your scene.
1. Enter Play mode.
1. To test the script, press the **Spacebar**. If a gamepad is connected, also press its right trigger and move its left stick.

    The **Console** window shows a **Jump**, **Use**, or **Move** message in the same frame as each input.

## Additional resources

- [Direct device workflow](using-direct-workflow.md)
- [Query and control gamepads in code](query-gamepads.md)
- [Polling actions](polling-actions.md)
- [Control types reference](control-types-reference.md)
- [Pointer devices introduction](pointers-introduction.md)
