---
uid: input-system-create-events
---

# Create events

Anyone can create and queue new input events against any existing Device. Queueing an input event is thread-safe, which means that event generation can happen in background threads.

> [!NOTE]
> Unity allocates limited memory to events that come from background threads. If background threads produce too many events, queueing an event from a thread blocks the thread until the main thread flushes out the background event queue.

Note that queuing an event doesn't immediately consume the event. Event processing happens on the next update (depending on [`InputSettings.updateMode`](update-mode.md), it is triggered either manually with [`InputSystem.Update`](xref:UnityEngine.InputSystem.InputSystem), or automatically as part of the Player loop).

## Sending state events

For Devices that have a corresponding "state struct" describing the state of the device, the easiest way of sending input to the Device is to simply queue instances of those structs:

[!code-cs[stateEvents](../DocCodeSamples.Tests/CreateEvents.cs#stateEvents)]

`Touchscreen` is somewhat special in that it expects its input to be in [`TouchState`](xref:UnityEngine.InputSystem.LowLevel.TouchState) format.

[!code-cs[touchStateEvents](../DocCodeSamples.Tests/CreateEvents.cs#touchStateEvents)]

> [!IMPORTANT]
> [Touch IDs](xref:UnityEngine.InputSystem.Controls.TouchControl) cannot be 0! A valid touch must have a non-zero touch ID. Concurrent touches must each have a unique ID. After a touch has ended, its ID can be reused &ndash; although it is recommended to not do so.

If the exact format of the state used by a given Device is not known, the easiest way to send input to it is to simply create a [`StateEvent`](xref:UnityEngine.InputSystem.LowLevel.StateEvent) from the Device itself:

[!code-cs[stateEventFromDevice](../DocCodeSamples.Tests/CreateEvents.cs#stateEventFromDevice)]

Alternatively, you can send events for individual Controls.

[!code-cs[deltaStateEvent](../DocCodeSamples.Tests/CreateEvents.cs#deltaStateEvent)]

Note that delta state events only work for Controls that are both byte-aligned and a multiple of 8 bits in size in memory. You can't send a delta state event for a button Control that is stored as a single bit, for example.
