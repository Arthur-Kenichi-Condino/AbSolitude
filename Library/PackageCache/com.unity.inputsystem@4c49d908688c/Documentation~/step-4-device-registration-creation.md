---
uid: input-system-step-4-device-registration
---

# Step 4 Device registration and creation

You now have a functioning device, but you haven't registered it (added it to the system) yet. This means you can't see the device when, for example, you create bindings in the [Input Actions Editor](input-actions-editor-window-reference.md).

You can register your device type with the system from within the code that runs automatically as part of Unity's startup. To do so, modify the definition of `MyDevice` like so:

[!code-cs[registerOnStartup](../DocCodeSamples.Tests/CreateCustomDevice.cs#registerOnStartup)]

This registers the Device type with the system and makes it available in the Control picker. However, you still need a way to add an instance of the Device when it is connected.

In theory, you could call [`InputSystem.AddDevice<MyDevice>()`](xref:UnityEngine.InputSystem.InputSystem) somewhere, but in a real-world setup you likely have to correlate the Input Devices you create with their identities in the third-party API.

It might be tempting to do something like this:

[!code-cs[externalIdProperty](../DocCodeSamples.Tests/CreateCustomDevice.cs#externalIdProperty)]

and then set that on the Device after calling [`AddDevice<MyDevice>`](xref:UnityEngine.InputSystem.InputSystem). However, this doesn't work as expected in the Unity Editor, because the Input System requires Devices to be created solely from their [`InputDeviceDescription`](xref:UnityEngine.InputSystem.Layouts.InputDeviceDescription) in combination with the chosen layout (and layout variant). In addition, the system supports a fixed set of mutable per-device properties such as device usages (that is, [`InputSystem.SetDeviceUsage()`](xref:UnityEngine.InputSystem.InputSystem) and related methods). This allows the system to easily recreate Devices after domain reloads in the Editor, as well as to create replicas of remote Devices when connecting to a Player. To comply with this requirement, you must cast that information provided by the third-party API into an [`InputDeviceDescription`](xref:UnityEngine.InputSystem.Layouts.InputDeviceDescription) and then use an [`InputDeviceMatcher`](xref:UnityEngine.InputSystem.Layouts.InputDeviceMatcher) to match the description to our custom `MyDevice` layout.

This example assumes that the third-party API has two callbacks, like this:

[!code-cs[thirdPartyApi](../DocCodeSamples.Tests/CreateCustomDevice.cs#thirdPartyApi)]

You can hook into those callbacks and create and destroy devices in response.

[!code-cs[deviceSupport](../DocCodeSamples.Tests/CreateCustomDevice.cs#deviceSupport)]
