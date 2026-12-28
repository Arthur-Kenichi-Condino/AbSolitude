---
uid: input-system-use-existing-layout
---

# Use an existing input device to create a layout

To use one of the existing C# [`InputDevice`](xref:UnityEngine.InputSystem.InputDevice) classes in code to interface with a device, you can build on an existing layout using JSON:

[!code-json[myDeviceJson](../DocCodeSamples.Tests/MyDeviceLayout.json)]

This example extends the `Gamepad` layout, but you can extend any existing layout.

You then register your layout with the system and then instantiate it:

[!code-cs[registerAndCreate](../DocCodeSamples.Tests/HidCreateCustomLayoutExisting.cs#registerAndCreate)]
