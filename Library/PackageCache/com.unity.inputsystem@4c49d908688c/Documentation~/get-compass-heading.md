---
uid: input-system-get-compass-heading
description: Read the direction that the device faces, relative to magnetic north or true north.
---

# Get the compass heading

Read the direction that the device faces, relative to magnetic north or true north, from the compass sensor.

Use the [`CompassSensor`](xref:UnityEngine.InputSystem.CompassSensor) device to get the heading of the device that your application runs on. Use it to rotate a map or to point content toward a real-world direction.

The heading is in degrees:

- 0 is north
- 90 is east
- 180 is south
- 270 is west

The compass sensor replaces the legacy [`Input.compass`](https://docs.unity3d.com/ScriptReference/Input-compass.html) API. Use only one of these APIs in a project. Both use the same platform heading service, so if you disable one, the other also stops getting updates.

## Read the heading

Like other sensors, the compass sensor is disabled by default, and its readings are valid only while it's enabled.

To read the heading:

1. Enable the sensor with [`InputSystem.EnableDevice`](xref:UnityEngine.InputSystem.InputSystem).
1. Check the [`headingAccuracy`](xref:UnityEngine.InputSystem.CompassSensor.headingAccuracy) control. A negative value means that the reading is unreliable.
1. Read the heading from the [`magneticHeading`](xref:UnityEngine.InputSystem.CompassSensor.magneticHeading) control, or from the [`trueHeading`](xref:UnityEngine.InputSystem.CompassSensor.trueHeading) control.
1. When you no longer need heading updates, disable the sensor with [`InputSystem.DisableDevice`](xref:UnityEngine.InputSystem.InputSystem).

## Example: Log the compass heading

The following example logs the heading when it changes by at least 1 degree, and ignores unreliable readings:

[!code-cs[compassSensor](../DocCodeSamples.Tests/ReadCompassHeadingExample.cs)]

## Sensor controls

The compass sensor has the following controls:

| **Control** | **Description** |
| :--- | :--- |
| [`magneticHeading`](xref:UnityEngine.InputSystem.CompassSensor.magneticHeading) | Heading relative to magnetic north, in degrees. |
| [`trueHeading`](xref:UnityEngine.InputSystem.CompassSensor.trueHeading) | Heading relative to true (geographic) north, in degrees. To learn when this value is available, refer to [Get the heading relative to true north](#get-the-heading-relative-to-true-north). |
| [`headingAccuracy`](xref:UnityEngine.InputSystem.CompassSensor.headingAccuracy) | Accuracy of the heading, in degrees. A negative value means that the reading is unreliable. |
| [`rawVector`](xref:UnityEngine.InputSystem.CompassSensor.rawVector) | Raw geomagnetic field on the x, y, and z axes of the device, in microteslas. On iOS, the axes are rotated to match the screen orientation. On the Web platform, this value is always (0, 0, 0). |
| [`timestamp`](xref:UnityEngine.InputSystem.CompassSensor.timestamp) | Time of the most recent reading, in seconds. On the Web platform, this is the time that the reading was received, because no measurement time is available. |

## Get the heading relative to true north

True north is the direction of the geographic North Pole. It differs from magnetic north by an amount that depends on where the device is, so calculating it requires the device location.

On Android, `trueHeading` is equal to `magneticHeading` until the location sensor delivers a reading. After that, `trueHeading` is corrected for the location of the device.

On iOS, `trueHeading` is valid only while the location sensor is also enabled and the user allowed location access.

On the Web platform, `trueHeading` is always equal to `magneticHeading`, because browsers don't report true north.

To get a heading relative to true north on Android and iOS, enable the [location sensor](get-device-location.md) as well as the compass sensor. In the example, enable Use True Heading.

Whether `trueHeading` needs the location sensor depends on the platform, so test the behavior on each platform that you target.

## Additional resources

- [Get the device location](get-device-location.md)
- [Query sensors in code](query-sensors.md)
- [Supported sensors reference](supported-sensors-reference.md)
- [`CompassSensor`](xref:UnityEngine.InputSystem.CompassSensor)
