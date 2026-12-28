---
uid: input-system-read-state-events
---

# Read state events

State events contain raw memory snapshots for Devices. As such, interpreting the data in the event requires knowledge about where and how individual state is stored for a given Device.

The easiest way to access state contained in a state event is to rely on the Device that the state is meant for. You can ask any Control to read its value from a given event rather than from its own internally stored state.

For example, the following code demonstrates how to read a value for [`Gamepad.leftStick`](xref:UnityEngine.InputSystem.Gamepad) from a state event targeted at a [`Gamepad`](xref:UnityEngine.InputSystem.Gamepad).

[!code-cs[readStateEvent](../DocCodeSamples.Tests/ReadStateEvents.cs#readStateEvent)]
