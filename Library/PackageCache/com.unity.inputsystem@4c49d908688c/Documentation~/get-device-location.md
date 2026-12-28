---
uid: input-system-get-device-location
description: Read the geographic location of the device from the location sensor.
---

# Get the device location

Read the geographic location of the device, such as its latitude and longitude, from the location sensor. Use it to place content on a map or to start events near a real-world place.

Use the [`LocationSensor`](xref:UnityEngine.InputSystem.LocationSensor) device to get the location of the device that your application runs on. The location sensor uses the device's location service, such as GPS. It reports:

- The latitude, longitude, and altitude of the device.
- The accuracy of the reading.
- The time the reading was taken.

The location sensor replaces the legacy [`Input.location`](https://docs.unity3d.com/ScriptReference/Input-location.html) API. Use only one of these APIs in a project. Both use the same platform location service, so if you disable one, the other also stops getting updates.

## Prerequisites

To get a location:

- The device must support location services, and location services must be on in the device settings.
- The user must allow your application to access the device location. When you enable the sensor, the operating system shows the permission prompt if the user hasn't decided yet. On the Web platform, the browser shows the prompt, and the page must use HTTPS.

## Read the location

Like other sensors, the location sensor is disabled by default. When you enable it, the location service starts in the background. It can take several seconds to get a first reading, so check the [`status`](xref:UnityEngine.InputSystem.LocationSensor.status) property before you use the readings.

To read the location:

1. Enable the sensor with [`InputSystem.EnableDevice`](xref:UnityEngine.InputSystem.InputSystem).
1. Check that `status` is `LocationServiceStatus.Running`. The status is one of the following values:

    - `Stopped`: The service isn't running, for example before you enable the sensor or after you disable it.
    - `Initializing`: The service is starting, and the readings aren't valid yet.
    - `Running`: The service is active, and its readings are valid.
    - `Failed`: The service can't start, for example because the user denied access.
1. Read the values from the [`latitude`](xref:UnityEngine.InputSystem.LocationSensor.latitude) and [`longitude`](xref:UnityEngine.InputSystem.LocationSensor.longitude) controls, and from the other controls you need.
1. When you no longer need location updates, disable the sensor with [`InputSystem.DisableDevice`](xref:UnityEngine.InputSystem.InputSystem). The location service uses power while it runs.

## Example: Log each new location reading

The following example logs each new location reading while the location service is running:

[!code-cs[locationSensor](../DocCodeSamples.Tests/ReadDeviceLocationExample.cs)]

## Avoid type name conflicts

Both the `UnityEngine` and `UnityEngine.InputSystem` namespaces define a `LocationServiceStatus` type. If your script uses both namespaces, write `UnityEngine.InputSystem.LocationServiceStatus` in full, as in the example, or add a `using` alias.

## Sensor controls

The location sensor has the following controls:

| **Control** | **Description** |
| :--- | :--- |
| [`latitude`](xref:UnityEngine.InputSystem.LocationSensor.latitude) | Latitude, in degrees. |
| [`longitude`](xref:UnityEngine.InputSystem.LocationSensor.longitude) | Longitude, in degrees. |
| [`altitude`](xref:UnityEngine.InputSystem.LocationSensor.altitude) | Altitude, in meters. |
| [`horizontalAccuracy`](xref:UnityEngine.InputSystem.LocationSensor.horizontalAccuracy) | Horizontal accuracy of the reading, in meters. |
| [`verticalAccuracy`](xref:UnityEngine.InputSystem.LocationSensor.verticalAccuracy) | Vertical accuracy of the reading, in meters. |
| [`timestamp`](xref:UnityEngine.InputSystem.LocationSensor.timestamp) | Time the reading was taken, in seconds since the epoch that the platform location service uses. |

To change how accurate the readings are and how far the device must move before the sensor reports a new reading, refer to [Location settings](location-settings.md).

## Handle a refused permission

If the user refuses the permission, `status` changes to `Failed` and never reaches `Running`. Check `status` to detect this, as the example does.

Don't use `isEnabledByUser` to detect a refusal. On Android and iOS, it tells you whether location services are on for the whole device, not whether your application has permission. On the Web platform, it's `false` until the first reading arrives.

On Android 12 and later, the user can allow approximate location only. The sensor then runs with lower accuracy.

## Include the location permission in your build

On Android and iOS, a build that uses the location service must include a location permission (Android) or a location usage description (iOS). Unity detects this when your compiled scripts reference the `LocationSensor` type.

- On Android, Unity adds the location permission to the manifest automatically.
- On iOS, enter a text in **Player Settings** > **Other Settings** > **Location Usage Description**. If a script references `LocationSensor` and this text is empty, the build fails.

If you access the location sensor only through a binding in an input actions asset, and no script references `LocationSensor`, the build doesn't include the permission or the usage description, and the location service fails to start at runtime. To fix this, do one of the following:

- Reference `LocationSensor` in a script, for example by reading `LocationSensor.current` once.
- Add the location permission and usage description to your build manually.

## Additional resources

- [Location settings](location-settings.md)
- [Query sensors in code](query-sensors.md)
- [Get the compass heading](get-compass-heading.md)
- [Supported sensors reference](supported-sensors-reference.md)
- [`LocationSensor`](xref:UnityEngine.InputSystem.LocationSensor)
