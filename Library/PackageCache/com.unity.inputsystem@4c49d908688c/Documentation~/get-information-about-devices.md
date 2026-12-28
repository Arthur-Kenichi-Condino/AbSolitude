---
uid: input-system-information-devices
---

# Get information about devices

Find out which input devices are connected, get a specific device, and read the information that identifies a device, such as its name, layout, and manufacturer.

Use this information to decide how to respond to a device, for example to show the device's name in your UI, or to handle a specific manufacturer's controller differently. If you only need to read the values of a device's controls, refer to [Read devices directly](read-devices-directly.md).

## List connected devices

To list connected devices, do one of the following:

- To list all currently connected devices, use [`InputSystem.devices`](xref:UnityEngine.InputSystem.InputSystem.devices). 
- To list only the devices of one type, use the `all` property of that type, such as [`Gamepad.all`](xref:UnityEngine.InputSystem.Gamepad.all):

[!code-cs[listDevices](../DocCodeSamples.Tests/GetInformationAboutDevices.cs#listDevices)]

Don't keep the array that `InputSystem.devices` returns. The array can become invalid when devices are added or removed, so query the property each time you need it. To find out when devices are added or removed, refer to [Monitor devices](monitor-devices.md).

## Get a specific device

To get a specific device, use one of the methods in the following table. Each method returns `null` if no matching device exists.

| **Device** | **Method** |
| :--- | :--- |
| The most recently used or connected device of that type. | The `current` property of the type, such as [`Gamepad.current`](xref:UnityEngine.InputSystem.Gamepad.current). Only some device types have this property. |
| The device of any type that received input most recently | [`InputSystem.GetDevice<TDevice>()`](xref:UnityEngine.InputSystem.InputSystem.GetDevice``1). Works with any device type, including your own. |
| A device by its name or layout | [`InputSystem.GetDevice(string)`](xref:UnityEngine.InputSystem.InputSystem.GetDevice(System.String)). |
| A device by its ID | [`InputSystem.GetDeviceById`](xref:UnityEngine.InputSystem.InputSystem.GetDeviceById(System.Int32)). |

[!code-cs[getDevice](../DocCodeSamples.Tests/GetInformationAboutDevices.cs#getDevice)]

To find the device that a player is using, refer to [Find the device a player is using](find-active-device.md).

## Read device information

To read the information that identifies a device, use the properties of [`InputDevice`](xref:UnityEngine.InputSystem.InputDevice):

[!code-cs[readInformation](../DocCodeSamples.Tests/GetInformationAboutDevices.cs#readInformation)]

The following table describes the properties:

| **Property** | **Description** |
| :--- | :--- |
| [`name`](xref:UnityEngine.InputSystem.InputControl.name) | The name of the device. If several devices have the same name, the Input System adds a number to make each name unique. |
| [`displayName`](xref:UnityEngine.InputSystem.InputControl.displayName) | A human-readable name for the device, for example to show in your UI. |
| [`layout`](xref:UnityEngine.InputSystem.InputControl.layout) | The name of the [layout](Layouts.md) that the Input System created the device from. |
| [`deviceId`](xref:UnityEngine.InputSystem.InputDevice.deviceId) | The unique ID of the device. The Input System doesn't reuse IDs in a session. For more information, refer to [Device IDs](device-ids.md). |
| [`description`](xref:UnityEngine.InputSystem.InputDevice.description) | The information that the device reported when the Input System discovered it, such as its product name, manufacturer, and interface. For more information, refer to [Device descriptions](device-descriptions.md). |
| [`usages`](xref:UnityEngine.InputSystem.InputControl.usages) | The usages assigned to the device, such as `LeftHand`. For more information, refer to [Device usages](device-usages.md). |
| [`native`](xref:UnityEngine.InputSystem.InputDevice.native) | Whether the device comes from the native back end (`true`) or was created in code (`false`). For more information, refer to [Native devices](native-devices.md). |
| [`enabled`](xref:UnityEngine.InputSystem.InputDevice.enabled) | Whether the device is enabled and receives input. For more information, refer to [Enable and disable devices](enable-disable-devices.md). |
| [`lastUpdateTime`](xref:UnityEngine.InputSystem.InputDevice.lastUpdateTime) | The timestamp of the last state event that updated the device. The timeline resets to 0 when you enter Play mode. |

## Additional resources

- [Monitor devices](monitor-devices.md)
- [Read devices directly](read-devices-directly.md)
- [Debug a device](debug-device.md)
- [Devices (scripting)](devices-scripting.md)
