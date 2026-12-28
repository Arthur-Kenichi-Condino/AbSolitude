---
uid: input-system-old-new-apis
---

# Corresponding old and new APIs

Below is a list comparing the API from the old Input Manager with the corresponding API for the new Input System package.
All of the new Input System package APIs listed below are in the `UnityEngine.InputSystem` namespace. The namespace is omitted here for brevity.

## Action-based input

Action-based input refers to reading pre-configured named axes, buttons, or other controls. ([Read more about Action-based input](./using-actions-workflow.md))

- In the old Input Manager, these are defined in the **Axes** list, in the **Input Manager** section of the **Project Settings** window. _(Below, left)_
- In the new Input System, these are defined in the [Input Actions Editor](input-actions-editor-window-reference.md), which can be found in the **Input System Package** section of the **Project Settings** window, or by opening an [action asset](action-assets.md). _(Below, right)_

![On the left, the old Input Manager Axes Configuration window, in Project settings. On the right, the new Input System's Input Actions Editor](Images/InputManagerVsInputActions.png)</br>_On the left, the old Input Manager Axes Configuration window, in Project settings. On the right, the new Input System's Input Actions Editor._

> [!NOTE]
> In some cases for named axes and buttons, the new Input System requires slightly more code than the old Input Manager, but this results in better performance. This is because in the new Input System, the logic is separated into two parts: the first is to find and store a reference to the action (usually done once, for example in your `Start` method), and the second is to read the action (usually done every frame, for example in your `Update` method). In contrast, the old Input Manager used a string-based API to "find" and "read" the value at the same time, because it was not possible to store a reference to a button or axis. This results in worse performance, because the axis or button is looked up each time the value is read.

To find and store references to actions, which can be axes or buttons use [`FindAction`](xref:UnityEngine.InputSystem.InputActionAsset). For example:

[!code-cs[findActions](../DocCodeSamples.Tests/CorrespondingOldNewApi.cs#findActions)]

Then, to read the action values, use the following:

|Input Manager (Old)|Input System (New)|
|--|--|
[`Input.GetAxis`](https://docs.unity3d.com/ScriptReference/Input.GetAxis.html)<br/>In the old Input Manager System, all axes are 1D and return float values. For example, to read the horizontal and vertical axes:<br/>`float h = Input.GetAxis("Horizontal");`<br/>`float v = Input.GetAxis("Vertical");`<br/><br/> | Use [`ReadValue`](xref:UnityEngine.InputSystem.InputBindingComposite`1) on the reference to the action to read the current value of the axis. In the new Input System, axes can be 1D, 2D or other value types. You must specify the correct value type that corresponds with how the action is set up. This example shows a 2D axis:<br/>`Vector2 moveVector = moveAction.ReadValue<Vector2>();`.<br/><br/>Unlike `Input.GetAxis`, `ReadValue` doesn't smooth the value, so input from keys and buttons changes to its full value immediately. For the Input System equivalents of axis properties such as **Gravity** and **Sensitivity**, refer to [Input Manager axis properties](#input-manager-axis-properties).<br/><br/>
[`Input.GetButton`](https://docs.unity3d.com/ScriptReference/Input.GetButton.html)<br/>Example:<br/>`bool jumpValue = Input.GetButton("Jump");`<br/><br/>|Use [`IsPressed`](xref:UnityEngine.InputSystem.InputAction) on the reference to the action to read the button value.<br/>Example:<br/>`bool jumpValue = jumpAction.IsPressed();`.<br/><br/>
[`Input.GetButtonDown`](https://docs.unity3d.com/ScriptReference/Input.GetButtonDown.html)<br/>Example: `bool jump = Input.GetButtonDown("Jump");`<br/><br/>|Use [`WasPressedThisFrame`](xref:UnityEngine.InputSystem.InputAction) on the reference to the action to read if the button was pressed this frame.<br/>Example: `bool jumpValue = jumpAction.WasPressedThisFrame();`.<br/><br/>
[`Input.GetButtonUp`](https://docs.unity3d.com/ScriptReference/Input.GetButtonUp.html)<br/>Example: `bool jump = Input.GetButtonUp("Jump");`<br/><br/>|Use [`WasReleasedThisFrame`](xref:UnityEngine.InputSystem.InputAction) on the reference to the action to read whether the button was released this frame.<br/>Example: `bool jumpValue = jumpAction.WasReleasedThisFrame();`.<br/><br/>
[`Input.GetAxisRaw`](https://docs.unity3d.com/ScriptReference/Input.GetAxisRaw.html)<br/>For example, to read the raw values of the horizontal and vertical axes:<br/>`float h = Input.GetAxisRaw("Horizontal");`<br/>`float v = Input.GetAxisRaw("Vertical");`<br/><br/>|No direct equivalent, but if there are [processors](Processors.md) associated with the action, you can use [`InputControl<>.ReadUnprocessedValue()`](xref:UnityEngine.InputSystem.InputControl`1) to read unprocessed values.<br/>Example: `Vector2 moveVector = moveAction.ReadUnprocessedValue();`<br/>Note: This returns the same value as ReadValue when there are no processors on the action.

### Input Manager axis properties

In the Input Manager, each axis has properties that change the value `Input.GetAxis` returns. The Input System has no axis settings. Instead, you add [processors](processors.md) and composite bindings to actions and bindings.

|Input Manager property|Input System equivalent|
|--|--|
|**Positive Button**, **Negative Button**|Use a [1D axis composite](composite-types-reference.md#1d-axis) with a positive and a negative binding.|
|**Dead**|Use the [Axis Deadzone or Stick Deadzone processor](built-in-processors.md). To change the default deadzone for all actions, use the **Default Deadzone Min** and **Default Deadzone Max** settings in [Default value properties](default-value-properties.md).|
|**Sensitivity** for analog input, such as a mouse or stick|Use the [Scale processor](built-in-processors.md) to multiply the value.|
|**Invert**|Use the [Invert processor](built-in-processors.md).|
|**Gravity**, and **Sensitivity** for keys and buttons|No built-in equivalent. The Input System doesn't smooth values over time, so the value changes immediately when the user presses or releases a key. To smooth the value, change it gradually in your own script, for example with [`Mathf.MoveTowards`](https://docs.unity3d.com/ScriptReference/Mathf.MoveTowards.html) each frame.|
|**Snap**|No direct equivalent. Because the Input System doesn't smooth values, the value already changes immediately when the user presses the opposite direction. To set the value when the user presses both directions at once, use the [`whichSideWins`](composite-types-reference.md#1d-axis) parameter of the 1D axis composite. By default, the value is 0.|

## Directly reading Gamepad and Joystick controls

Directly reading hardware controls bypasses the new Input System's action-based workflow, which has some benefits and some drawbacks. ([Read more about directly reading devices](./using-direct-workflow.md))


|Input Manager (Old)|Input System (New)|
|--|--|
[`Input.GetKey`](https://docs.unity3d.com/ScriptReference/Input.GetKey.html)<br/>Example: `Input.GetKey(KeyCode.JoystickButton0)`<br/><br/>|Use [`isPressed`](xref:UnityEngine.InputSystem.Controls.ButtonControl) on the corresponding Gamepad button.<br/>Example: `Gamepad.current.buttonNorth.isPressed`.<br/>
[`Input.GetKeyDown`](https://docs.unity3d.com/ScriptReference/Input.GetKeyDown.html)<br/>Example: `Input.GetKeyDown(KeyCode.JoystickButton0)`<br/><br/>|Use [`wasPressedThisFrame`](xref:UnityEngine.InputSystem.Controls.ButtonControl) on the corresponding Gamepad button.<br/>Example: `Gamepad.current.buttonNorth.wasPressedThisFrame`.<br/>
[`Input.GetKeyUp`](https://docs.unity3d.com/ScriptReference/Input.GetKeyUp.html)<br/>Example: `Input.GetKeyUp(KeyCode.JoystickButton0)`<br/><br/>|Use [`wasReleasedThisFrame`](xref:UnityEngine.InputSystem.Controls.ButtonControl) on the corresponding Gamepad button.<br/>Example: `Gamepad.current.buttonNorth.wasReleasedThisFrame`.<br/>
[`Input.GetJoystickNames`](https://docs.unity3d.com/ScriptReference/Input.GetJoystickNames.html)|There is no API that corresponds to this exactly, but there are examples of [how to read all connected devices here](query-gamepads.md#discover-all-connected-devices).
[`Input.IsJoystickPreconfigured`](https://docs.unity3d.com/ScriptReference/Input.IsJoystickPreconfigured.html)|Not needed. Devices which derive from [`Gamepad`](xref:UnityEngine.InputSystem.Gamepad) always correctly implement the mapping of axes and buttons to the corresponding [`InputControl`](xref:UnityEngine.InputSystem.InputControl) members of the [`Gamepad`](xref:UnityEngine.InputSystem.Gamepad) class. [`Input.ResetInputAxes`](https://docs.unity3d.com/ScriptReference/Input.ResetInputAxes.html)

## Keyboard

|Input Manager (Old)|Input System (New)|
|--|--|
[`Input.GetKey`](https://docs.unity3d.com/ScriptReference/Input.GetKey.html)<br/>Example: `Input.GetKey(KeyCode.Space)`<br/><br/>|Use [`isPressed`](xref:UnityEngine.InputSystem.Controls.ButtonControl) on the corresponding key.<br/> Example: `Keyboard.current.spaceKey.isPressed`<br/><br/>
[`Input.GetKeyDown`](https://docs.unity3d.com/ScriptReference/Input.GetKeyDown.html)<br/>Example: `Input.GetKeyDown(KeyCode.Space)`<br/><br/>|Use [`wasPressedThisFrame`](xref:UnityEngine.InputSystem.Controls.ButtonControl) on the corresponding key.<br/> Example: `Keyboard.current.spaceKey.wasPressedThisFrame`<br/><br/>
[`Input.GetKeyUp`](https://docs.unity3d.com/ScriptReference/Input.GetKeyUp.html)<br/>Example: `Input.GetKeyUp(KeyCode.Space)`<br/><br/>|Use [`wasReleasedThisFrame`](xref:UnityEngine.InputSystem.Controls.ButtonControl) on the corresponding key.<br/> Example: `Keyboard.current.spaceKey.wasReleasedThisFrame`<br/><br/>
[`Input.anyKey`](https://docs.unity3d.com/ScriptReference/Input-anyKey.html)|Use [`onAnyButtonPress`](xref:UnityEngine.InputSystem.InputSystem).<br/>This also includes controller buttons as well as keyboard keys.
[`Input.anyKeyDown`](https://docs.unity3d.com/ScriptReference/Input-anyKeyDown.html)|Use [`Keyboard.current.anyKey.wasUpdatedThisFrame`](xref:UnityEngine.InputSystem.Keyboard)
[`Input.compositionCursorPos`](https://docs.unity3d.com/ScriptReference/Input-compositionCursorPos.html)|Use [`Keyboard.current.SetIMECursorPosition(myPosition)`](xref:UnityEngine.InputSystem.Keyboard)<br/>The coordinate origin is platform-dependent: upper-left on Windows and Linux, and lower-left in the macOS Player and Game view.
[`Input.compositionString`](https://docs.unity3d.com/ScriptReference/Input-compositionString.html)|Subscribe to the [`Keyboard.onIMECompositionChange`](xref:UnityEngine.InputSystem.Keyboard).
[`Input.imeCompositionMode`](https://docs.unity3d.com/ScriptReference/Input-imeCompositionMode.html)|Use: [`Keyboard.current.SetIMEEnabled(true)`](xref:UnityEngine.InputSystem.Keyboard)<br/>Refer to [Keyboard text input documentation](read-keyboard-text-input.md#working-with-input-from-input-method-editors).
[`Input.imeIsSelected`](https://docs.unity3d.com/ScriptReference/Input-imeIsSelected.html)|Use: [`Keyboard.current.imeSelected`](xref:UnityEngine.InputSystem.Keyboard)
[`Input.inputString`](https://docs.unity3d.com/ScriptReference/Input-inputString.html)|Subscribe to the [`Keyboard.onTextInput`](xref:UnityEngine.InputSystem.Keyboard) event:<br/>`Keyboard.current.onTextInput += character => /* ... */;`

## Check device capability and availability

Some Input Manager properties, such as [`Input.mousePresent`](https://docs.unity3d.com/ScriptReference/Input-mousePresent.html) and
[`Input.stylusTouchSupported`](https://docs.unity3d.com/ScriptReference/Input-stylusTouchSupported.html), answer
two questions at once, and answer them differently depending on the platform:

- On some platforms they check only whether the platform has the device type.
- On some platforms they perform hardware detection and report on the state of the device.

The new Input System separates the two:

| **Question** | **Property** | **Explanation** |
| :--- | :--- | :--- |
| **Does this platform support this kind of input at all?** | [`Mouse.isSupported`](xref:UnityEngine.InputSystem.Mouse), [`Pen.isSupported`](xref:UnityEngine.InputSystem.Pen) and [`Touchscreen.isPressureSupported`](xref:UnityEngine.InputSystem.Touchscreen). | These don't change while the application runs, so you only need to read them once and decide whether to offer device-specific functionality. |
|  **Can a device deliver input right now?** | `Gamepad.current != null && Gamepad.current.enabled` | Replace  Gamepad with any device type you need. | 

Check both `current` and `enabled`:

- A non-null `current` means a device object is registered. Some platforms register a device whether or not hardware is attached.
- [`enabled`](xref:UnityEngine.InputSystem.InputDevice) tells you whether a device delivers input.

Check both, because a removed device still reports `enabled` as `true`, as the following code shows:

- The Device Simulator simulates a touch device and disables the built-in mouse and pen without removing them. Therefore, `current` stays non-null while `enabled` becomes false.
- Read `current` each time rather than caching a device reference. Removing a device doesn't disable it, so a cached reference needs [`added`](xref:UnityEngine.InputSystem.InputDevice) as well.
- Reading `current` at the point of use removes the need for the `added` check, because removing a device resets `current` to `null`.

[!code-cs[cachedDeviceChecks](../DocCodeSamples.Tests/CorrespondingOldNewApi.cs#cachedDeviceChecks)]

The capability properties answer a different question from the Input Manager properties they replace, so the two can report different values. On platforms where an Input Manager property performs real hardware detection, the capability property reports what the platform supports instead, which can be `true` where the old property was `false`. The [Mouse](#mouse) and [Touch and Pen](#touch-and-pen) tables note where this applies.

## Mouse

`MonoBehaviour.OnMouse` events, such as [MonoBehaviour.OnMouseDown](https://docs.unity3d.com/ScriptReference/MonoBehaviour.OnMouseDown.html), are supported in Unity 6.4 and later.

|Input Manager (Old)|Input System (New)|
|--|--|
[`Input.GetMouseButton`](https://docs.unity3d.com/ScriptReference/Input.GetMouseButton.html)<br/>Example: `Input.GetMouseButton(0)`|Use [`isPressed`](xref:UnityEngine.InputSystem.Controls.ButtonControl) on the corresponding mouse button.<br/>Example: `Mouse.current.leftButton.isPressed`
[`Input.GetMouseButtonDown`](https://docs.unity3d.com/ScriptReference/Input.GetMouseButtonDown.html)<br/>Example: `Input.GetMouseButtonDown(0)`|Use [`wasPressedThisFrame`](xref:UnityEngine.InputSystem.Controls.ButtonControl) on the corresponding mouse button.<br/>Example: `Mouse.current.leftButton.wasPressedThisFrame`
[`Input.GetMouseButtonUp`](https://docs.unity3d.com/ScriptReference/Input.GetMouseButtonUp.html)<br/>Example: `Input.GetMouseButtonUp(0)`|Use [`wasReleasedThisFrame`](xref:UnityEngine.InputSystem.Controls.ButtonControl) on the corresponding mouse button.<br/>Example: `Mouse.current.leftButton.wasReleasedThisFrame`
[`Input.GetAxis`](https://docs.unity3d.com/ScriptReference/Input.GetAxis.html) with the **Mouse X** and **Mouse Y** axes<br/>Example: `float x = Input.GetAxis("Mouse X");`|Use [`Mouse.current.delta.ReadValue()`](xref:UnityEngine.InputSystem.Mouse)<br/>Example: `Vector2 delta = Mouse.current.delta.ReadValue();`<br/>**Note:** The Input System reports the mouse delta without the scaling that the Input Manager applied, so the values are larger. On Windows and macOS, the Input Manager halved the platform's mouse delta, and the default Mouse X and Mouse Y axes multiplied it by their Sensitivity of `0.1`. To reproduce the old values on those platforms, multiply the delta by either `0.05` or `0.5` times the value of the Sensitivity (not Delta) you set on the axis.
[`Input.mousePosition`](https://docs.unity3d.com/ScriptReference/Input-mousePosition.html)|Use [`Mouse.current.position.ReadValue()`](xref:UnityEngine.InputSystem.Mouse)<br/>Example: `Vector2 position = Mouse.current.position.ReadValue();`<br/> **Note:** Mouse simulation from touch isn't implemented yet.
[`Input.mousePresent`](https://docs.unity3d.com/ScriptReference/Input-mousePresent.html)|Use [`Mouse.isSupported`](xref:UnityEngine.InputSystem.Mouse) to check whether the platform supports mouse input at all.<br/>Example: `if (Mouse.isSupported) ShowMouseSettings();`<br/>**Note:** Answers a different question from the Input Manager property. Refer to [Device capability and device availability](#device-capability-and-device-availability). The Input System doesn't currently deliver mouse input on iOS, iPadOS or visionOS, so `Mouse.isSupported` is `false` there even though the platform itself supports indirect mice.
[`Input.mouseScrollDelta`](https://docs.unity3d.com/ScriptReference/Input-mouseScrollDelta.html)|Use [`Mouse.current.scroll.ReadValue()`](xref:UnityEngine.InputSystem.Mouse)<br/>Example: `Vector2 scroll = Mouse.current.scroll.ReadValue();`<br/>**Note:** By default, the Input System converts the scroll delta of each scroll event to a range of -1 to 1 on every platform. If several scroll events arrive in one input update, `ReadValue` returns their sum, which can be outside that range. To keep the platform's own scroll units instead, set [`InputSettings.scrollDeltaBehavior`](xref:UnityEngine.InputSystem.InputSettings.scrollDeltaBehavior) to `KeepPlatformSpecificInputRange`.

## Touch and Pen

|Input Manager (Old)|Input System (New)|
|--|--|
[`Input.GetTouch`](https://docs.unity3d.com/ScriptReference/Input.GetTouch.html)<br/>For example:<br/>`Touch touch = Input.GetTouch(0);`<br/>`Vector2 touchPos = touch.position;`|Use [`EnhancedTouch.Touch.activeTouches[i]`](xref:UnityEngine.InputSystem.EnhancedTouch.Touch)<br/>Example: `Vector2 touchPos = EnhancedTouch.Touch.activeTouches[0].position;`<br/> **Note:** Enable enhanced touch support first by calling [`EnhancedTouchSupport.Enable()`](xref:UnityEngine.InputSystem.EnhancedTouch.EnhancedTouchSupport).
[`Input.multiTouchEnabled`](https://docs.unity3d.com/ScriptReference/Input-multiTouchEnabled.html)|There is no direct equivalent, because this is a setting rather than a hardware capability. To get the same first-touch-wins behaviour, read [`primaryTouch`](xref:UnityEngine.InputSystem.Touchscreen) instead of iterating all touches, or bind to `<Touchscreen>/primaryTouch`.<br/>Example: `if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)`<br/>**Note:** Two differences from setting `Input.multiTouchEnabled = false`. First, `primaryTouch` filters only itself: [`touches`](xref:UnityEngine.InputSystem.Touchscreen), the `<Touchscreen>/touch*` bindings and [`EnhancedTouch`](xref:UnityEngine.InputSystem.EnhancedTouch.Touch) still report every finger, whereas the legacy setting suppressed additional touches globally. Second, when the finger that started the primary touch lifts while other fingers are still down, the primary touch is retained rather than ended until the last finger is released, so a control bound to it stays actuated in the meantime.
[`Input.simulateMouseWithTouches`](https://docs.unity3d.com/ScriptReference/Input-multiTouchEnabled.html)|No corresponding API yet.
[`Input.stylusTouchSupported`](https://docs.unity3d.com/ScriptReference/Input-stylusTouchSupported.html)|Use [`Pen.isSupported`](xref:UnityEngine.InputSystem.Pen) to check whether the platform supports pen input at all.<br/>Example: `if (Pen.isSupported) ShowPenSettings();`<br/>**Note:** Answers a different question from the Input Manager property. Refer to [Check device capability and availability](#check-device-capability-and-availability).
[`Input.touchCount`](https://docs.unity3d.com/ScriptReference/Input-touchCount.html)|[`EnhancedTouch.Touch.activeTouches.Count`](xref:UnityEngine.InputSystem.EnhancedTouch.Touch)<br/> **Note:** Enable enhanced touch support first by calling [`EnhancedTouchSupport.Enable()`](xref:UnityEngine.InputSystem.EnhancedTouch.EnhancedTouchSupport)
[`Input.touches`](https://docs.unity3d.com/scriptreference/input-touches.html)|[`EnhancedTouch.Touch.activeTouches`](xref:UnityEngine.InputSystem.EnhancedTouch.Touch)<br/> **Note:** Enable enhanced touch support first by calling [`EnhancedTouchSupport.Enable()`](xref:UnityEngine.InputSystem.EnhancedTouch.EnhancedTouchSupport)
[`Input.touchPressureSupported`](https://docs.unity3d.com/ScriptReference/Input-touchPressureSupported.html)|Use [`Touchscreen.isPressureSupported`](xref:UnityEngine.InputSystem.Touchscreen) to check whether the platform delivers a real pressure value with touch input.<br/>Example: `if (Touchscreen.isPressureSupported) UsePressureForBrushWidth();`<br/>**Note:** When this is `false`, don't read meaning into [`pressure`](xref:UnityEngine.InputSystem.Controls.TouchControl): either the platform doesn't measure it, in which case it reports a platform-dependent constant while a finger is down, or the Input System couldn't determine whether it does. This is a platform-wide answer rather than a device-specific one.
[`Input.touchSupported`](https://docs.unity3d.com/ScriptReference/Input-touchSupported.html)|[`Touchscreen.current != null`](xref:UnityEngine.InputSystem.Touchscreen)<br/>**Note:** On the Web platform, the Input System adds a touchscreen device when your app starts, whether or not the user's device has a touchscreen, because web browsers don't reliably report touch support. On the Web, `Touchscreen.current` isn't `null` even without a touchscreen, so respond to touch input when it arrives instead.
[`Input.backButtonLeavesApp`](https://docs.unity3d.com/ScriptReference/Input-backButtonLeavesApp.html)|No corresponding API yet.<br/><br/>To detect the Android back button yourself, read the **Escape** key, for example `Keyboard.current.escapeKey.wasPressedThisFrame`. For more information, refer to [Detect the Android back button](query-keyboards.md#detect-the-android-back-button).
[`GetPenEvent`](https://docs.unity3d.com/ScriptReference/Input.GetPenEvent.html)<br/>[`GetLastPenContactEvent`](https://docs.unity3d.com/ScriptReference/Input.GetLastPenContactEvent.html)<br/>[`ResetPenEvents`](https://docs.unity3d.com/ScriptReference/Input.ResetPenEvents.html)<br/>[`ClearLastPenContactEvent`](https://docs.unity3d.com/ScriptReference/Input.ClearLastPenContactEvent.html)|Use: [`Pen.current`](xref:UnityEngine.InputSystem.Pen)<br/>See the [Pen, tablet and stylus support](devices-pen.md) docs for more information.
<hr/>


Note: [`UnityEngine.TouchScreenKeyboard`](https://docs.unity3d.com/ScriptReference/TouchScreenKeyboard.html) is not part of the old Input Manager API, so you can continue to use it when migrating to the new Input System package.

## Sensors

|Input Manager (Old)|Input System (New)|
|--|--|
[`Input.acceleration`](https://docs.unity3d.com/ScriptReference/Input-acceleration.html)|[`Accelerometer.current.acceleration.ReadValue()`](xref:UnityEngine.InputSystem.Accelerometer).
[`Input.accelerationEventCount`](https://docs.unity3d.com/ScriptReference/Input-accelerationEventCount.html)<br/>[`Input.accelerationEvents`](https://docs.unity3d.com/ScriptReference/Input-accelerationEvents.html)|Acceleration events aren't made available separately from other input events. See the [accelerometer code sample on the Sensors page](query-sensors.md#measure-a-devices-acceleration).
[`Input.compass`](https://docs.unity3d.com/ScriptReference/Input-compass.html)|Use [`CompassSensor`](xref:UnityEngine.InputSystem.CompassSensor). Enable it with `InputSystem.EnableDevice(CompassSensor.current)`, then read:<br/>[`CompassSensor.current.magneticHeading.ReadValue()`](xref:UnityEngine.InputSystem.CompassSensor) for the heading in degrees relative to magnetic north.<br/>`trueHeading.ReadValue()` for the heading relative to geographic north.<br/>`headingAccuracy.ReadValue()` for the accuracy of the heading in degrees.<br/>`rawVector.ReadValue()` for the raw geomagnetic field in microteslas.
[`Input.compensateSensors`](https://docs.unity3d.com/ScriptReference/Input-compensateSensors.html)|[`InputSettings.compensateForScreenOrientation`](xref:UnityEngine.InputSystem.InputSettings).
[`Input.deviceOrientation`](https://docs.unity3d.com/ScriptReference/Input-deviceOrientation.html)|[`DeviceOrientationSensor.current.orientation.ReadValue()`](xref:UnityEngine.InputSystem.DeviceOrientationSensor).
[`Input.gyro`](https://docs.unity3d.com/ScriptReference/Input-gyro.html)|The `UnityEngine.Gyroscope` class is replaced by multiple separate sensor Devices in the new Input System:<br/>[`Gyroscope`](xref:UnityEngine.InputSystem.Gyroscope) to measure angular velocity.<br/>[`GravitySensor`](xref:UnityEngine.InputSystem.GravitySensor) to measure the direction of gravity.<br/>[`AttitudeSensor`](xref:UnityEngine.InputSystem.AttitudeSensor) to measure the orientation of the device.<br/>[`Accelerometer`](xref:UnityEngine.InputSystem.Accelerometer) to measure the total acceleration applied to the device.<br/>[`LinearAccelerationSensor`](xref:UnityEngine.InputSystem.LinearAccelerationSensor) to measure acceleration applied to the device, compensating for gravity.
[`Input.gyro.attitude`](https://docs.unity3d.com/ScriptReference/Gyroscope-attitude.html)|[`AttitudeSensor.current.attitude.ReadValue()`](xref:UnityEngine.InputSystem.AttitudeSensor).
[`Input.gyro.enabled`](https://docs.unity3d.com/ScriptReference/Gyroscope-enabled.html)|Get: `Gyroscope.current.enabled`<br/>Set:<br/>`InputSystem.EnableDevice(Gyroscope.current);`<br/>`InputSystem.DisableDevice(Gyroscope.current);`<br/><br/> **Note:** The new Input System replaces `UnityEngine.Gyroscope` with multiple separate sensor devices. Substitute [`Gyroscope`](xref:UnityEngine.InputSystem.Gyroscope) with other sensors in the sample as needed. Refer to the notes for `Input.gyro` for details.
[`Input.gyro.gravity`](https://docs.unity3d.com/ScriptReference/Gyroscope-gravity.html)|[`GravitySensor.current.gravity.ReadValue()`](xref:UnityEngine.InputSystem.GravitySensor)
[`Input.gyro.rotationRate`](https://docs.unity3d.com/ScriptReference/Gyroscope-rotationRate.html)|[`Gyroscope.current.angularVelocity.ReadValue()`](xref:UnityEngine.InputSystem.Gyroscope).<br/><br/>**Note**: Some platforms remove the sensor bias from these values and some don't, so the two values don't necessarily match. Use [`BiasCorrectedGyroscope`](xref:UnityEngine.InputSystem.BiasCorrectedGyroscope) when you need the bias removed on every platform that provides it.
[`Input.gyro.rotationRateUnbiased`](https://docs.unity3d.com/ScriptReference/Gyroscope-rotationRateUnbiased.html)|[`BiasCorrectedGyroscope.current.angularVelocity.ReadValue()`](xref:UnityEngine.InputSystem.BiasCorrectedGyroscope).<br/><br/>**Note**: This device is present only on platforms that can supply a bias-corrected value, so check that [`BiasCorrectedGyroscope.current`](xref:UnityEngine.InputSystem.BiasCorrectedGyroscope) isn't `null` before you use it.
[`Input.gyro.updateInterval`](https://docs.unity3d.com/ScriptReference/Gyroscope-updateInterval.html)|[`Sensor.samplingFrequency`](xref:UnityEngine.InputSystem.Sensor)<br/>Example:<br/>`Gyroscope.current.samplingFrequency = 1.0f / updateInterval;`<br/><br/>__Notes__:<br/>[`samplingFrequency`](xref:UnityEngine.InputSystem.Sensor) is in Hz, not in seconds as [`updateInterval`](https://docs.unity3d.com/ScriptReference/Gyroscope-updateInterval.html), so you need to divide 1 by the value.<br/><br/>The new Input System replaces `UnityEngine.Gyroscope` with multiple separate sensor devices. Substitute [`Gyroscope`](xref:UnityEngine.InputSystem.Gyroscope) with other sensors in the sample as needed. See the notes for `Input.gyro` above for details.
[`Input.gyro.userAcceleration`](https://docs.unity3d.com/ScriptReference/Gyroscope-userAcceleration.html)|[`LinearAccelerationSensor.current.acceleration.ReadValue()`](xref:UnityEngine.InputSystem.LinearAccelerationSensor)
[`Input.location`](https://docs.unity3d.com/ScriptReference/Input-location.html)|[`LocationSensor`](xref:UnityEngine.InputSystem.LocationSensor).<br/>Start/Stop:<br/>`InputSystem.EnableDevice(LocationSensor.current);`<br/>`InputSystem.DisableDevice(LocationSensor.current);`<br/>Read the last fix from the controls, for example `LocationSensor.current.latitude.ReadValue()` (also `longitude`, `altitude`, `horizontalAccuracy`, `verticalAccuracy`, `timestamp`).<br/>Query lifecycle and permission with [`LocationSensor.current.status`](xref:UnityEngine.InputSystem.LocationSensor.status) and [`LocationSensor.current.isEnabledByUser`](xref:UnityEngine.InputSystem.LocationSensor.isEnabledByUser).<br/>Set the requested accuracy and update-distance with `LocationSensor.current.Configure(accuracyInMeters, updateDistanceInMeters)`, or `LocationSensor.current.ResetConfiguration()` to revert to the project defaults [`InputSettings.locationAccuracy`](xref:UnityEngine.InputSystem.InputSettings.locationAccuracy) and [`InputSettings.locationDistanceThreshold`](xref:UnityEngine.InputSystem.InputSettings.locationDistanceThreshold).<br/>Note: on Android and iOS the location permission and usage description are auto-added to the build only when your code references `LocationSensor` directly. If you use `LocationSensor` only through an `.inputactions` binding, you can either reference the type in code (for example `LocationSensor.current`) or add the permission and usage description manually.
[`Input.GetAccelerationEvent`](https://docs.unity3d.com/ScriptReference/Input.GetAccelerationEvent.html)|See notes for `Input.accelerationEvents` above.
