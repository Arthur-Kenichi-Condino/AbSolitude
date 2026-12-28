---
uid: input-system-query-sensors
---

# Query sensors in code

To determine whether a particular sensor is present, you can use its `.current` getter.

[!code-cs[sensorPresent](../DocCodeSamples.Tests/QuerySensors.cs#sensorPresent)]

Unlike other devices, sensors are disabled by default. To enable a sensor, call [`InputSystem.EnableDevice`](xref:UnityEngine.InputSystem.InputSystem).

[!code-cs[enableSensor](../DocCodeSamples.Tests/QuerySensors.cs#enableSensor)]

To disable a sensor, call [`InputSystem.DisableDevice`](xref:UnityEngine.InputSystem.InputSystem).

[!code-cs[disableSensor](../DocCodeSamples.Tests/QuerySensors.cs#disableSensor)]

To check whether a sensor is currently enabled, use [`InputDevice.enabled`](xref:UnityEngine.InputSystem.InputDevice.enabled).

[!code-cs[sensorEnabled](../DocCodeSamples.Tests/QuerySensors.cs#sensorEnabled)]

## Sample sensor frequency

Sensors sample continuously at a set interval. You can set or query the sampling frequency for each sensor using the [`samplingFrequency`](xref:UnityEngine.InputSystem.Sensor.samplingFrequency) property. The frequency is expressed in Hertz (number of samples per second).

[!code-cs[samplingFrequency](../DocCodeSamples.Tests/QuerySensors.cs#samplingFrequency)]

## Measure a device's acceleration

Use the accelerometer to measure the acceleration of a device. This is useful to control content by moving a device around. It reports the acceleration measured on a device both due to moving the device around, and due to gravity pulling the device down. You can use GravitySensor and LinearAccelerationSensor to get separate values for these. Values are affected by the [Compensate Orientation](compensate-orientation.md) setting.

The following code traces all input events on the [`Accelerometer.current`](xref:UnityEngine.InputSystem.Accelerometer) device.

[!code-cs[accelerometerTrace](../DocCodeSamples.Tests/QuerySensors.cs#accelerometerTrace)]

## Determine the orientation of a device

Use the attitude sensor to determine the orientation of a device. This is useful to control content by rotating a device. Values are affected by the [Compensate Orientation](compensate-orientation.md) setting.

To detect only whether the device is upright in portrait or landscape, or lying flat, refer to [Get the physical orientation of a device](get-device-orientation.md).

On Android devices, there are two types of attitude sensors: [`RotationVector`](https://developer.android.com/reference/android/hardware/Sensor#TYPE_ROTATION_VECTOR) and [`GameRotationVector`](https://developer.android.com/reference/android/hardware/Sensor#TYPE_GAME_ROTATION_VECTOR).

Some Android devices have both types of sensor, while other devices may only have one or the other type available. These two types of attitude sensor behave slightly differently to each other. You can [read about the differences between them here](https://developer.android.com/guide/topics/sensors/sensors_position#sensors-pos-gamerot).

Because of this variety in what type of rotation sensors are available across devices, when you require input from a rotation sensor on Android devices, you should include code that checks for your preferred type of rotation sensor with a fallback to the alternative type of rotation sensor if it is not present. For example:

[!code-cs[androidAttitudeSensor](../DocCodeSamples.Tests/QuerySensors.cs#androidAttitudeSensor)]
