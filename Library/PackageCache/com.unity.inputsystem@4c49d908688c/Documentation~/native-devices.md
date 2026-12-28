---
uid: input-system-native-devices
---

# Native devices

Understand which devices come from the hardware, and how the Input System keeps track of them when they have no matching layout or disconnect.

Native devices are devices that the [built-in back end](Architecture.md#the-built-in-back-end) reports, such as connected gamepads, keyboards, and mice. Devices you create in script, such as test devices or [on-screen controls](on-screen-controls.md), aren't native. Use this information to tell the two kinds apart, to understand why a device appears when you register a layout for it, and to keep references to a device valid when it disconnects and reconnects.

## Native and script-created devices

To check whether a device is native, read its [`InputDevice.native`](xref:UnityEngine.InputSystem.InputDevice.native) property. The property is `true` for devices that the back end reports, and `false` for devices you add in script with [`InputSystem.AddDevice`](xref:UnityEngine.InputSystem.InputSystem.AddDevice*). For example, to ignore test devices and on-screen controls, skip devices whose `native` property is `false`.

## How the Input System remembers native devices

The Input System remembers native devices in two situations: when it has no matching layout for a device, and when a device disconnects.

### Native devices without a matching layout

The Input System keeps a record of every device the back end reports, including devices it has no layout for. If you later register a [layout](Layouts.md) that matches one of these devices, the Input System uses that layout to create the device.

To make the Input System use your own layout for a specific native device, refer to [Use your own layout for a native device](use-own-layout-native-device.md).

### Disconnected native devices

When a native device disconnects, the Input System keeps it in [`InputSystem.disconnectedDevices`](xref:UnityEngine.InputSystem.InputSystem.disconnectedDevices). If the device reconnects, the Input System reuses the same [`InputDevice`](xref:UnityEngine.InputSystem.InputDevice) instance, so references to the device stay valid and the [Player Input Manager component](player-input-manager-component.md) can assign it to the same [user](user-management.md) again.

To get a notification when a device disconnects, subscribe to [`InputSystem.onDeviceChange`](xref:UnityEngine.InputSystem.InputSystem.onDeviceChange) and check for [`InputDeviceChange.Disconnected`](xref:UnityEngine.InputSystem.InputDeviceChange.Disconnected).

## Additional resources

- [Use your own layout for a native device](use-own-layout-native-device.md)
- [Manually add and remove devices](manually-add-remove-devices.md)
- [Add a layout from JSON](add-layout-from-json.md)
- [Override layout definitions](override-layout-definitions.md)
