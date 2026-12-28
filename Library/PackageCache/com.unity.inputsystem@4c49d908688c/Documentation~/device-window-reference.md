---
uid: input-system-device-window-reference
---

# Input Debugger device window reference

Explore the device details, control values, and input events in the Input Debugger device window to check whether the Input System receives the data you expect from a device.

The device window displays general information about a device, the real-time state of its controls, and the input events that the device generates. To open it, go to **Window** > **Analysis** > **Input Debugger**, then double-click the device in the **Devices** list. You can also right-click (macOS: **Ctrl**+click) the device and select **Open Device Debug View**.

![The device window for a mouse, with the device properties at the top, the Controls (Editor State) section in the middle, and the Events section at the bottom.](Images/InputDebuggerDeviceWindow.png)

## Device window properties

The top of the device window displays general information about the device. The device window contains the following properties.

| **Property** | **Description** |
| :--- | :--- |
| **Name** | Displays the name of the device. |
| **Layout** | Displays the name of the layout that the Input System uses for the device. |
| **Type** | Displays the C# class of the device. |
| **Interface** | Displays the interface that the device connects through, such as `HID`. Appears only if the device reports it. |
| **Product** | Displays the product name that the device reports. Appears only if the device reports it. |
| **Manufacturer** | Displays the manufacturer name that the device reports. Appears only if the device reports it. |
| **Version** | Displays the version that the device reports. Appears only if the device reports it. |
| **Serial Number** | Displays the serial number that the device reports. Appears only if the device reports it. |
| **Device ID** | Displays the ID that the Input System assigns to the device. |
| **Usages** | Displays the usages assigned to the device, such as `LeftHand`. Appears only if the device has usages. |
| **Flags** | Displays the state flags of the device, such as `Native` or `CanRunInBackground`. Appears only if the device has flags set. |
| **Keyboard Layout** | Displays the keyboard layout that the operating system reports. Appears only for keyboards. |
| **Sample Frequency** | Displays how often the Input System receives events or samples from the device, in hertz (Hz), averaged over one second. In parentheses, it also displays the target frequency that the device reports, or `n/a` if the device doesn't report one, and the Input System polling frequency. Compare the values to check whether the device delivers input at the rate you expect. |
| **Processing Delay** | Displays the average, minimum, and maximum latency from the creation of an input event or reading until the Input System processes it. The value doesn't include any additional input delay caused by the operating system, drivers, or device communication, or any additional output latency caused by processing, rendering, GPU swap chains, or display refresh rate. |

**Sample Frequency** and **Processing Delay** appear about one second after the window opens, and update once per second. If the device sends no input during that second, **Sample Frequency** shows `0.000 Hz` and **Processing Delay** shows `n/a`.

## Controls section

The section is named **Controls (Player State)** in Play mode and **Controls (Editor State)** otherwise. It lists the controls of the device and their current values. Use it to verify whether the data that the Input System receives from the device is what you expect.

The following table describes the columns in the list of controls.

| **Column** | **Description** |
| :--- | :--- |
| **Name** | The name of the control. Expand a control to display its child controls. |
| **Display Name** | The name of the control as it appears in the UI. |
| **Layout** | The layout of the control. |
| **Type** | The C# class of the control. |
| **Format** | The format of the control's state data, such as `BIT` or `FLT`. |
| **Offset** | The position of the control's state data, in bytes, from the start of the device's state. |
| **Bit** | The position of the control's state data, in bits, within the byte at **Offset**. |
| **Size (Bits)** | The size of the control's state data, in bits. |
| **Optimized** | `+` if the Input System reads the control's value through an optimized code path, or `-` if it doesn't. |
| **Value** | The current value of the control. |

The following table describes the buttons in the section's toolbar.

| **Button** | **Description** |
| :--- | :--- |
| **HID Descriptor** | Opens the **HID Descriptor** window, which displays the HID descriptor of the device and each of its controls. Appears only for devices that use the Human Interface Device (HID) protocol. |
| **State** | Opens a window, titled with the device's display name, that displays the current state of the device and updates in real time. To inspect a snapshot of the state, turn off **Live** in the window's toolbar. |

## Events section

The **Events** section lists the input events that the device generates. The following table describes the items in the section's toolbar.

| **Item** | **Description** |
| :--- | :--- |
| Trace size field | Sets the memory, in KB, that the window uses to store events. The default is 512 KB, or less for devices with a small state. When the trace is full, the window overwrites the oldest events. |
| **Clear** | Removes all events from the list. |
| **Pause** | Stops recording new events. Select it again to resume. |
| **Record Frames** | Adds a marker to the list at the start of each frame, so you can tell which frame each event belongs to. |
| **Save** | Saves the events to an `.inputtrace` file. |
| **Load** | Loads events from an `.inputtrace` file and replays them to the devices with the recorded device IDs, which might not include this device. Recording pauses while the replay runs. To replay a recording on other devices, refer to [Replay a recording](record-events.md#replay-a-recording). |

The following table describes the columns in the list of events.

| **Column** | **Description** |
| :--- | :--- |
| **Id** | The ID of the event. |
| **Type** | The type code of the event, such as `STAT` for a state event or `DLTA` for a delta state event. |
| **Device** | The ID of the device that generated the event. |
| **Size** | The size of the event, in bytes. |
| **Time** | The time when the event occurred, in seconds since the application started. |
| **Details** | The state format of the event, such as `MOUS`. For delta state events, it also shows the offset of the state data. |

To display the state of the device at the time of a state event, double-click the event, or right-click it and select **Inspect**. To compare the state of the device across several events, select the events, right-click them, and select **Compare**. The window that opens shows a value column for each event, named **Value A**, **Value B**, and so on.

## Additional resources

- [Devices](devices.md)
- [Input events](input-events.md)
- [Introduction to Human Interface Devices](hid-specification-introduction.md)
- [Monitor devices](monitor-devices.md)
- [Record events](record-events.md)
