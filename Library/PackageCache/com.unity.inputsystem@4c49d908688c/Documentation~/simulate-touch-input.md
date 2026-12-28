---
uid: input-system-simulate-touch
---

# Simulate touches

You can simulate touch input from [pointer devices](pointers-introduction.md) such as [mouse](devices-mouse.md) and [pen](devices-pen.md) devices in the following ways:

* [Enable touch simulation in the Unity Editor](#enable-touch-simulation-in-the-unity-editor).
* [Add touch simulation to a GameObject](#add-touch-simulation-to-a-gameobject).
* [Enable touch simulation in startup code](#enable-touch-simulation-in-startup-code).

## Enable touch simulation in the Unity Editor

To enable touch simulation in the Unity Editor, perform the following steps:

1. Open the [Input Debugger](the-input-debugger-window.md) (**Window** > **Analysis** > **Input Debugger**)
1. Select the **Options** dropdown, and enable **Simulate Touch Input From Mouse or Pen**.

## Add touch simulation to a GameObject

Add the [`TouchSimulation`](xref:UnityEngine.InputSystem.EnhancedTouch.TouchSimulation) MonoBehaviour to a GameObject in your scene. `TouchSimulation` adds a [`Touchscreen`](xref:UnityEngine.InputSystem.Touchscreen) device and automatically mirrors input on any [Pointer](xref:UnityEngine.InputSystem.Pointer) device to the virtual touchscreen device.

## Enable touch simulation in startup code

Call [`TouchSimulation.Enable`](xref:UnityEngine.InputSystem.EnhancedTouch.TouchSimulation.Enable) somewhere in your startup code:

[!code-cs[enableTouchSimulation](../DocCodeSamples.Tests/SimulateTouchInput.cs#enableTouchSimulation)]

## Troubleshoot touch simulation

If simulated touches don't appear in your app, check the following:

* If you use the [Player Input component](player-input-component.md), the player's control scheme must include the touchscreen. Simulated touches come from a separate touchscreen device, so for a single player, the component usually switches to a touch control scheme automatically. If it doesn't, for example because **Auto-Switch** is disabled or there are several players, switch to a control scheme that includes the touchscreen yourself, such as the **Touch** scheme in the default project-wide actions. For example, call `playerInput.SwitchCurrentControlScheme("Touch", Touchscreen.current)`.
* If you read touches with the [enhanced touch API](xref:UnityEngine.InputSystem.EnhancedTouch.Touch), such as `Touch.activeTouches`, call [`EnhancedTouchSupport.Enable`](xref:UnityEngine.InputSystem.EnhancedTouch.EnhancedTouchSupport) first. Otherwise, the API throws an `InvalidOperationException` with the message `EnhancedTouch API is not enabled; call EnhancedTouchSupport.Enable()`. Touch simulation and enhanced touch support are separate, so you must enable both.
* If the [Device Simulator](https://docs.unity3d.com/Manual/device-simulator-introduction.html) view is open, it suppresses events from touch simulation, and the Input Debugger's **Options** menu shows **Simulate Touch Input From Mouse or Pen (events suppressed by Device Simulator view)**. The Device Simulator view simulates touches itself, so use it instead, or close it.
