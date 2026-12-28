---
uid: input-system-unity-remote
description: Use an iOS or Android device and the Unity Remote app to test touch and sensor input in Play mode in the Editor.
---

# Test mobile input in the Editor with Unity Remote

Use an iOS or Android device and the Unity Remote app to test touch and sensor input in Play mode in the Editor.

Unity Remote is an app for iOS and Android that sends touch and sensor input from a mobile device to the Unity Editor while your application runs in Play mode. The mobile device displays your application's **Game** view, so you can test mobile input without building your application and deploying it to the mobile device.

Unity Remote doesn't send joystick or gamepad input from the mobile device to the Editor.

## Prerequisites

Before you use Unity Remote, complete the following tasks:

- Install the Unity Remote app on your iOS or Android device. For more information, refer to [Unity Remote](https://docs.unity3d.com/Manual/UnityRemote5.html) in the Unity Manual.
- For an Android device, install the Android SDK and enable USB debugging on the device.

## Send input from a mobile device to the Editor

To send input from a mobile device to the Editor, connect the mobile device to your computer, then set up the Editor to receive input from it:

1. Use a USB cable to connect the mobile device to your computer.
1. Open the Unity Remote app on the mobile device.
1. In the Editor, go to **Edit** > **Project Settings** > **Editor**.
1. In the **Unity Remote** section, set **Device** to **Any iOS Device** or **Any Android Device**, to match your mobile device.
1. Enter Play mode.

When Unity Remote connects to the Editor, the mobile device displays the **Game** view, the Input System adds Input System devices that receive input from the mobile device, and the Console window displays `Unity Remote connected to input!`.

To test Unity Remote with a ready-made scene, [import](Installation.md#import-samples-and-demos) the Unity Remote sample that comes with the Input System package, open its `UnityRemoteTest` scene, then follow the previous steps.

## Read input from the mobile device

When Unity Remote connects, the Input System adds the following Input System devices, with the [`InputDevice.remote`](xref:UnityEngine.InputSystem.InputDevice) flag set to `true`:

- [`Touchscreen`](xref:UnityEngine.InputSystem.Touchscreen)
- [`Accelerometer`](xref:UnityEngine.InputSystem.Accelerometer)
- [`DeviceOrientationSensor`](xref:UnityEngine.InputSystem.DeviceOrientationSensor)

When the mobile device reports that it has a gyroscope, the Input System also adds the following gyroscope-based sensors:

- [`Gyroscope`](xref:UnityEngine.InputSystem.Gyroscope)
- [`AttitudeSensor`](xref:UnityEngine.InputSystem.AttitudeSensor)
- [`LinearAccelerationSensor`](xref:UnityEngine.InputSystem.LinearAccelerationSensor)
- [`GravitySensor`](xref:UnityEngine.InputSystem.GravitySensor)

You can use these Input System devices like local devices. The Input System converts touch coordinates from the mobile device to screen coordinates in the **Game** view.

To read sensor input from the mobile device:

1. If a gyroscope-based sensor is disabled, use [`InputSystem.EnableDevice`](xref:UnityEngine.InputSystem.InputSystem) to enable it. When you enable any gyroscope-based sensor, Unity Remote turns on the gyroscope on the mobile device. When you disable all of them, Unity Remote turns it off. The accelerometer is always enabled.
1. Optional: To change how often the mobile device sends gyroscope data, set [`Sensor.samplingFrequency`](xref:UnityEngine.InputSystem.Sensor) on any one gyroscope-based sensor. The setting applies to all the gyroscope-based sensors, because they share the mobile device's gyroscope. It doesn't affect the accelerometer.
1. Read the sensor controls as you do for local sensors. For more information, refer to [Query sensors in code](query-sensors.md).

When Unity Remote disconnects, the Input System removes the Input System devices that it added for the mobile device.

## Additional resources

- [Unity Remote](https://docs.unity3d.com/Manual/UnityRemote5.html)
- [Touch devices](devices-touch.md)
- [Sensors](devices-sensors.md)
- [Install the Input System package](Installation.md)
