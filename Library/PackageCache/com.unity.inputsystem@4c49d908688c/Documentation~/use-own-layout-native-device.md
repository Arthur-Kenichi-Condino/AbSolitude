---
uid: input-system-use-own-layout-native-device
---

# Use your own layout for a native device

Make the Input System use your own layout when the built-in back end discovers a specific device.

By default, the Input System creates a native device with the registered layout that best matches the description of the device. If no layout matches an HID that reports a supported usage, such as a joystick or gamepad, the Input System generates a layout for it. For more information, refer to [Auto-generated layouts](hid-specification-introduction.md#auto-generated-layouts). To use your own layout for a specific device instead, describe the device in your layout, and then register the layout.

This page explains how to do this with a layout in JSON, for a device that uses a registered layout. If the device is an HID that uses a generated layout or has no layout, create a layout that matches its HID reports instead. For more information, refer to [Use a custom class to create a layout](hid-create-custom-layout-class.md). To match a layout that you define in C# to a specific device, refer to [Device matching](device-matching.md).

For information about how the Input System keeps a record of devices that have no matching layout, refer to [Native devices](native-devices.md#native-devices-without-a-matching-layout).

## Register a layout for a native device

To make the Input System use your own layout for a specific native device:

1. Connect the device.
1. Open the **Input Debugger** window. To open the window, go to **Window** > **Analysis** > **Input Debugger**.
1. In the **Devices** list, right-click the device and select **Copy Device Description**. The description is in JSON format, and contains the values to match, such as `product` and `manufacturer`.
1. Double-click the device to open the device window, and note the name in the **Layout** field. This is the layout that the device uses.
1. Create a layout in JSON that extends the current layout of the device, and add a `device` section with values from the device description. For example:

    ```json
    {
        "name": "MyController",
        "extend": "<current_layout_name>",
        "device": {
            "product": "MyController",
            "manufacturer": "MyCompany"
        }
    }
    ```

    Replace `<current_layout_name>` with the name from the **Layout** field. Extending the current layout keeps the state format of the device, so that the Input System can still read its input. Matching ignores case. A string in the `device` section that contains only letters, digits, and spaces, such as `MyController`, must match the whole value. Any other string is a regular expression that can match part of the value. To match the whole value with a regular expression, start it with `^` and end it with `$`, such as `^My-Controller$`.

    Every property in the `device` section must match the device. To make sure the Input System picks your layout over the current one, include more properties from the device description than the current layout matches, such as `interface`, `product`, and `manufacturer`. If your layout matches the same number of properties as the current layout, the Input System keeps the current layout.

1. Use [`InputSystem.RegisterLayout`](xref:UnityEngine.InputSystem.InputSystem.RegisterLayout*) to register the JSON string every time your application starts, in both the Unity Editor and builds.

The Input System now creates the device with your layout. If the device is already connected, the Input System recreates it with your layout, so you don't need to reconnect it.

The following example registers the layout at startup. In the example, the layout extends `Gamepad`. Replace `Gamepad` with the name from the **Layout** field.

[!code-cs[registerLayout](../DocCodeSamples.Tests/UseOwnLayoutNativeDevice.cs#registerLayout)]

## Additional resources

- [Native devices](native-devices.md)
- [Add a layout from JSON](add-layout-from-json.md)
- [Override layout definitions](override-layout-definitions.md)
- [Device matching](device-matching.md)
- [Input Debugger device window reference](device-window-reference.md)
