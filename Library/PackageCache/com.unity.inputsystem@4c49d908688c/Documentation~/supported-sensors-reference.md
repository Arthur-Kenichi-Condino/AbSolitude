---
uid: input-system-supported-sensors-ref
---

# Supported sensors reference

Each sensor device implements one or more controls that represent the data read by the sensor. The following sensors are available:

| Sensor | Description | Android | iOS | Web |
| :---- | :---- | :---- | :---- | :---- |
| [`Accelerometer`](xref:UnityEngine.InputSystem.Accelerometer) | Measures the acceleration of a device. | Yes | Yes | Yes |
| [`Gyroscope`](xref:UnityEngine.InputSystem.Gyroscope) | Measures the angular velocity of a device. Some platforms remove the sensor bias from this value and some don't. Refer to [Gyroscope bias and drift](gyroscope-bias-and-drift.md). | Yes | Yes | Yes |
| [`BiasCorrectedGyroscope`](xref:UnityEngine.InputSystem.BiasCorrectedGyroscope) | Measures the angular velocity of a device with the sensor bias removed. Refer to [Gyroscope bias and drift](gyroscope-bias-and-drift.md). | Yes | Yes | No |
| [`GravitySensor`](xref:UnityEngine.InputSystem.GravitySensor) | Determines the direction of the gravity vector relative to the device. | Yes | Yes | Yes |
| [`AttitudeSensor`](xref:UnityEngine.InputSystem.AttitudeSensor) | Determine the orientation of a device. | Yes | Yes | Yes |
| [`DeviceOrientationSensor`](xref:UnityEngine.InputSystem.DeviceOrientationSensor) | Reports the physical orientation of the device as a discrete value (for example portrait, landscape, face up or face down). Refer to [Get the physical orientation of a device](get-device-orientation.md). | Yes | Yes | Yes |
| [`LinearAccelerationSensor`](xref:UnityEngine.InputSystem.LinearAccelerationSensor) | Measures the acceleration of a device unaffected by gravity. | Yes | Yes | Yes |
| [`MagneticFieldSensor`](xref:UnityEngine.InputSystem.MagneticFieldSensor) | Represents the magnetic field that affects the device. | Yes | No | No |
| [`CompassSensor`](xref:UnityEngine.InputSystem.CompassSensor) | Reports the device's heading relative to magnetic and true north. Refer to [Get the compass heading](get-compass-heading.md). | Yes | Yes | Yes |
| [`LocationSensor`](xref:UnityEngine.InputSystem.LocationSensor) | Reports the device's geographic location (latitude, longitude, altitude) using GPS. Refer to [Get the device location](get-device-location.md). To set its accuracy and update distance, refer to [Location settings](location-settings.md). | Yes | Yes | Yes |
| [`LightSensor`](xref:UnityEngine.InputSystem.LightSensor) | Represents the ambient light measured by the device. | Yes | No | No |
| [`PressureSensor`](xref:UnityEngine.InputSystem.PressureSensor) | Represents the atmospheric pressure measured by the device. | Yes | No | No |
| [`ProximitySensor`](xref:UnityEngine.InputSystem.ProximitySensor) | Measures how close the device is to the user. | Yes | No | No |
| [`HumiditySensor`](xref:UnityEngine.InputSystem.HumiditySensor) | Represents the ambient air humidity. | Yes | No | No |
| [`AmbientTemperatureSensor`](xref:UnityEngine.InputSystem.AmbientTemperatureSensor) | Represents the ambient air temperature. | Yes | No | No |
| [`StepCounter`](xref:UnityEngine.InputSystem.StepCounter) | Represents the user's footstep count. | Yes | Yes | No |
| [`HingeAngle`](xref:UnityEngine.InputSystem.HingeAngle) | Represents the hinge angle of foldable devices. | Yes | No | No |
