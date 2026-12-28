---
uid: input-system-monitor-devices
---

# Monitor devices

To be notified when new Devices are added or existing Devices are removed, use [`InputSystem.onDeviceChange`](xref:UnityEngine.InputSystem.InputSystem).

[!code-cs[deviceChanges](../DocCodeSamples.Tests/MonitorDevices.cs#deviceChanges)]

[`InputSystem.onDeviceChange`](xref:UnityEngine.InputSystem.InputSystem) delivers notifications for other device-related changes as well. See the [`InputDeviceChange` enum](xref:UnityEngine.InputSystem.InputDeviceChange) for more information.
