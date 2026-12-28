---
uid: input-system-simulate-input
---

# Input simulation methods

Compare the ways to send input to a device without its hardware, for example to test your input code, drive a virtual device, or replay input that you recorded.

The Input System has several ways to simulate input. Some work only in the Unity Editor or in tests, and others also work in builds.

## Simulation methods by goal

| **Goal** | **Method** | **Works in builds** | **More information** |
| :--- | :--- | :--- | :--- |
| Feed input in automated tests | The `Press`, `Release`, `PressAndRelease`, `Set`, and `Trigger` methods of [`InputTestFixture`](xref:UnityEngine.InputSystem.InputTestFixture). | Test builds only. Not available in normal player builds. | [Write tests](write-tests.md) |
| Send input to a device as if it came from the hardware | [`InputSystem.QueueStateEvent`](xref:UnityEngine.InputSystem.InputSystem.QueueStateEvent*) or [`InputSystem.QueueDeltaStateEvent`](xref:UnityEngine.InputSystem.InputSystem.QueueDeltaStateEvent*). The Input System processes the events in its next update. | Yes. | [Create events](create-events.md) |
| Change the state of a device immediately, without the event queue | [`InputState.Change`](xref:UnityEngine.InputSystem.LowLevel.InputState.Change*). | Yes. | [Synthesize a device state change](synthesize-device-state-change.md) |
| Create a virtual device to send input to | [`InputSystem.AddDevice`](xref:UnityEngine.InputSystem.InputSystem.AddDevice*). | Yes. | [Manually add and remove devices](manually-add-remove-devices.md) |
| Replay input that you recorded | [`InputEventTrace.Replay`](xref:UnityEngine.InputSystem.LowLevel.InputEventTrace.Replay*). | Yes. | [Record events](record-events.md) |
| Simulate touch input with a mouse or pen | The **Simulate Touch Input From Mouse or Pen** option in the **Input Debugger** window, the [`TouchSimulation`](xref:UnityEngine.InputSystem.EnhancedTouch.TouchSimulation) component, or the **Device Simulator** window. | Input Debugger option and Device Simulator: No, Editor only. `TouchSimulation`: Yes. | [Simulate touches](simulate-touch-input.md), [Device Simulation](device-simulation.md) |
| Let users drive a device with buttons and sticks on the screen | The [**On-Screen Button**](xref:UnityEngine.InputSystem.OnScreen.OnScreenButton) and [**On-Screen Stick**](xref:UnityEngine.InputSystem.OnScreen.OnScreenStick) components. | Yes. | [Create on-screen controls](on-screen-controls.md) |

## Additional resources

- [Input events](input-events.md)
- [Device states](device-states.md)
- [Testing](Testing.md)
- [Device Simulation](device-simulation.md)
