---
uid: input-system-layout-builder
---

# Add a layout using Layout Builder

Finally, the Input System can also build layouts on the fly in code. This is useful for Device interfaces such as [HID](hid-specification.md) that supply descriptive information for each Device.

To build layouts dynamically in code, you can use the [`InputControlLayout.Builder`](xref:UnityEngine.InputSystem.Layouts.InputControlLayout.Builder) API.

Here's the same layout from the previous examples constructed programmatically:

[!code-cs[layoutBuilder](../DocCodeSamples.Tests/AddLayoutUsingLayoutBuilder.cs#layoutBuilder)]
