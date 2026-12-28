---
uid: input-system-listen-to-events
---

# Listen to events

If you want to do any monitoring or processing on incoming events yourself, subscribe to the [`InputSystem.onEvent`](xref:UnityEngine.InputSystem.InputSystem) callback.

[!code-cs[onEvent](../DocCodeSamples.Tests/ListenToEvents.cs#onEvent)]

An [`IObservable`](https://docs.microsoft.com/en-us/dotnet/api/system.iobservable-1) interface is provided to more conveniently process events.

[!code-cs[firstButtonPress](../DocCodeSamples.Tests/ListenToEvents.cs#firstButtonPress)]

To enumerate the controls that have value changes in an event, you can use [`InputControlExtensions.EnumerateChangedControls`](xref:UnityEngine.InputSystem.InputControlExtensions).

[!code-cs[changedControls](../DocCodeSamples.Tests/ListenToEvents.cs#changedControls)]

This is significantly more efficient than manually iterating over [`InputDevice.allControls`](xref:UnityEngine.InputSystem.InputDevice) and reading out the value of each control from the event.
