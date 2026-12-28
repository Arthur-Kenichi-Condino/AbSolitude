---
uid: input-system-how-do-i
---
# Common input tasks

Find the instructions for common input tasks, grouped by topic.

## Read input from devices

* [Check whether the user pressed a key or button this frame](read-devices-directly.md)
* [Check whether the user pressed any key or button](xref:UnityEngine.InputSystem.InputSystem.onAnyButtonPress)
* [Get the mouse or pointer position](query-mouse-devices.md)
* [Get all current touches from the touchscreen](touch-polling.md#read-all-touches)
* [Detect which GameObject the user clicks or touches](detect-clicks-on-gameobjects.md)

## Find and manage devices

* [Find all connected gamepads](query-gamepads.md#discover-all-connected-devices)
* [Find the device a player is using, for example to show matching button prompts](find-active-device.md)
* [Find out when the user connects or disconnects a device](monitor-devices.md)
* [Add a deadzone to gamepad sticks](query-gamepads.md#add-a-deadzone-to-a-gamepad)
* [Check which devices are connected, and their state](debug-device.md)

## Set up actions and bindings

* [Create a simple action, such as **Fire**](create-edit-delete-actions.md)
* [Make an action trigger only after the user holds a button for some time](built-in-interactions.md#hold)
* [Use a positive and a negative button to drive an axis](composite-types-reference.md#1d-axis)
* [Let players rebind their controls](rebind-action-runtime.md)
* [Display the name or icon of the control bound to an action](display-bindings.md)

## Create custom devices and layouts

* [Create your own custom device](hid-create-custom-layout.md)
* [Handle gamepad data in a format different from `GamepadState`](xref:UnityEngine.InputSystem.LowLevel.GamepadState)
* [Use your own layout when the native back end discovers a specific device](use-own-layout-native-device.md)

## Work with XR devices

* [Target or swap the left-hand and right-hand XR controllers](xref:UnityEngine.InputSystem.XR.XRController.leftHand)
* [Give head tracking an extra update before rendering](xref:UnityEngine.InputSystem.XR.XRHMD)

## Debug input

* [Record input events](record-events.md)
* [Monitor input events as the Input System processes them](listen-to-events.md)
