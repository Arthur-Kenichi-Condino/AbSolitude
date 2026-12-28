---
uid: input-system-record-events
---

# Record events

Record input events with an event trace, save them to a file, and replay them.

Use the [`InputEventTrace`](xref:UnityEngine.InputSystem.LowLevel.InputEventTrace) class to record the input events from one or all devices, for example to reproduce a bug, to write automated tests that replay real input, or to inspect exactly what a device sends. This page explains how to record events and inspect them, how to save a recording to a file, and how to replay a recording.

> [!NOTE]
> To record and replay input without writing your own recording code, import the **Input Recorder** sample from the Input System package in the **Package Manager** window. The sample contains an `InputRecorder` component that captures and replays input from any device.

## Record events and inspect them

Record events when you want to examine in code which events your devices send, for example to log them while you investigate a bug.

To record events and inspect them:

1. Use the `InputEventTrace` constructor to create a trace. To change the default settings, pass the following optional arguments:
    - A device, to record events from that device only. By default, the trace records events from all devices.
    - `growBuffer: true`, to let the buffer grow when it's full. By default, the trace stores 1 MB of events and then overwrites the oldest events.
1. Optionally, to replay the trace frame by frame later, set [`recordFrameMarkers`](xref:UnityEngine.InputSystem.LowLevel.InputEventTrace.recordFrameMarkers) to `true`.
1. Use `Enable` to start recording. The trace records events while your application runs.
1. Read the events from the trace, for example with a `foreach` loop.
1. Use `Dispose` to free the native memory of the trace when you finish.

The following example starts recording in one method, and reads and logs the recorded events in another:

[!code-cs[recordEvents](../DocCodeSamples.Tests/RecordEvents.cs#recordEvents)]

## Save a recording to a file

Save a trace to a file to keep a recording after your application closes, for example to attach it to a bug report or to use it as test data. You can then load the trace in a later session to inspect or replay it.

To save a trace and load it again:

1. Use [`WriteTo`](xref:UnityEngine.InputSystem.LowLevel.InputEventTrace.WriteTo*) to write the trace to a file or a stream.
1. Use one of the following methods to load the trace:
    - [`LoadFrom`](xref:UnityEngine.InputSystem.LowLevel.InputEventTrace.LoadFrom*), to load the trace into a new `InputEventTrace`.
    - [`ReadFrom`](xref:UnityEngine.InputSystem.LowLevel.InputEventTrace.ReadFrom*), to load the trace into an existing `InputEventTrace`.
1. Use `Dispose` to free the native memory of the loaded trace when you finish with it.

The following example saves a trace to a file and loads it again:

[!code-cs[writeAndLoadTrace](../DocCodeSamples.Tests/RecordEvents.cs#writeAndLoadTrace)]

## Replay a recording

Replay a trace to send the recorded events to the Input System again, so that your application responds as if the user repeated the same input. You can replay a trace that you recorded in the current session, or a trace that you loaded from a file.

To replay a trace:

1. Use [`Replay`](xref:UnityEngine.InputSystem.LowLevel.InputEventTrace.Replay*) to create a [`ReplayController`](xref:UnityEngine.InputSystem.LowLevel.InputEventTrace.ReplayController) for the trace. If the trace is still recording, `Replay` stops the recording.
1. Choose which devices receive the replayed events:
    - To send the events to the devices that the trace recorded, don't change any settings. Use this option for a trace that you recorded in the current session, while the recorded devices are still connected.
    - To create new devices for the replay, use `WithAllDevicesMappedToNewInstances`. Use this option for a trace that you loaded from a file, because the device IDs in the trace might not match the devices in the current session.
    - To send the events of one recorded device to a different device, use `WithDeviceMappedFromTo`.
1. Use one of the play methods in the following table to start playback.
1. Use `Dispose` to dispose of the controller after playback finishes, for example in `LateUpdate` when the controller's `finished` property is `true`. Disposing of the controller removes any devices it created, so also dispose of it before you start another replay, and when the object that owns it is destroyed. Don't dispose of the controller in an `OnFinished` callback, because the Input System invokes the callback before it processes the last replayed events, so those events are lost.

The following table lists the methods that start playback.

| **Method** | **Playback** |
| --- | --- |
| `PlayAllEvents` | Queues all remaining events at once. |
| `PlayAllFramesOneByOne` | Replays the events of one recorded frame in each update. The trace must contain frame markers. Otherwise, the method replays all events in the first frame. |
| `PlayAllEventsAccordingToTimestamps` | Replays events at times that match their original timing as closely as possible. |

The following example script takes a recorded or loaded trace, replays it on new devices with its original timing, and disposes of the controller when the replay finishes. Unity requires the file name of a script to match its class name, so save the script as `ReplayRecording.cs`. To use it, add it to a GameObject in your scene, and call `ReplayTrace` with the trace.

[!code-cs[replayTrace](../DocCodeSamples.Tests/ReplayRecording.cs#replayTrace)]

> [!NOTE]
> Text that the user types into UI text fields during recording doesn't appear during replay. The uGUI `InputField` and the UI Toolkit `TextField` receive text through a separate native pipeline that replay doesn't feed. Key presses are still recorded and replayed, and you can read them through `Keyboard.current`.

## Additional resources

* [Listen to events](listen-to-events.md)
* [Input events](input-events.md)
* [Debugging](Debugging.md)
