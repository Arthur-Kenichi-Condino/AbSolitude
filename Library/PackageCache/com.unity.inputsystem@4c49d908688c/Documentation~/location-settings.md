---
uid: input-system-location-settings
---

# Location settings

Use the location settings to set the accuracy of location readings from the [`LocationSensor`](xref:UnityEngine.InputSystem.LocationSensor) device, and how often the sensor reports new readings.

| **Property** | **Description** |
| :--- | :--- |
| **Location Accuracy** | The accuracy you want location readings to have, in meters. The default is 10 meters. Smaller values increase power use. Note that the accuracy a device provides depends on its hardware and platform. |
| **Location Distance Threshold** | The minimum distance, in meters, the device must move before the location sensor reports a new reading. The default is 10 meters. A larger value reports readings less often, which can lower power use. |

Both settings accept values of 0 or greater. The Input System treats negative values as 0.

## Change location settings at runtime


To use different values at runtime, call [`LocationSensor.Configure`](xref:UnityEngine.InputSystem.LocationSensor.Configure(System.Single,System.Single)). 

To reset to the default values, call [`LocationSensor.ResetConfiguration`](xref:UnityEngine.InputSystem.LocationSensor.ResetConfiguration).

If the location sensor is enabled when you change its configuration, readings might pause briefly while the new values apply. If the sensor is disabled, the new values apply when you enable it.

## Additional resources

- [Get the device location](get-device-location.md)
- [Query sensors in code](query-sensors.md)
- [Supported sensors reference](supported-sensors-reference.md)
- [Create a settings asset](create-settings-asset.md)
