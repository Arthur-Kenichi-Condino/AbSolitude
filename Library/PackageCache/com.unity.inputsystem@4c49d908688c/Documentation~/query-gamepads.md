---
uid: input-system-query-gamepads
---

# Query and control gamepads in code

You can use the methods in the Gamepad class to access information about the gamepads connected to your application.

## Discover all connected devices

There are various ways to discover the currently connected devices. To query a list of all connected devices (doesn't allocate; read-only access) use the following:

[!code-cs[listDevices](../DocCodeSamples.Tests/QueryGamepads.cs#listDevices)]

To get notified when a device is added or removed:

[!code-cs[deviceChange](../DocCodeSamples.Tests/QueryGamepads.cs#deviceChange)]

To find all gamepads and joysticks:

[!code-cs[findGamepadsAndJoysticks](../DocCodeSamples.Tests/QueryGamepads.cs#findGamepadsAndJoysticks)]

## Access gamepad buttons

To access a gamepad button, use its accessor property on [`Gamepad`](xref:UnityEngine.InputSystem.Gamepad), such as [`Gamepad.leftShoulder`](xref:UnityEngine.InputSystem.Gamepad.leftShoulder):

[!code-cs[gamepadButtonAccessor](../DocCodeSamples.Tests/QueryGamepads.cs#gamepadButtonAccessor)]

Gamepads have both Xbox-style and PlayStation-style aliases on buttons. For example, the following properties all retrieve the same north face button:

[!code-cs[gamepadButtonAliases](../DocCodeSamples.Tests/QueryGamepads.cs#gamepadButtonAliases)]

## Add a deadzone to a gamepad

Deadzones prevent accidental input due to slight variations in where gamepad sticks come to rest at their center point. They allow a certain small inner area where the input is considered to be zero even if the input is slightly off from the zero position.

To add a deadzone to gamepad stick, put a [stick deadzone Processor](built-in-processors.md) on the sticks, like this:

[!code-json[myGamepadDeadzoneLayout](../DocCodeSamples.Tests/MyGamepadDeadzoneLayout.json)]

You can do the same in your C# state structs:

[!code-cs[stickDeadzoneState](../DocCodeSamples.Tests/QueryGamepads.cs#stickDeadzoneState)]

The gamepad layout already adds stick deadzone processors which take their minimum and maximum values from [`InputSettings.defaultDeadzoneMin`](xref:UnityEngine.InputSystem.InputSettings.defaultDeadzoneMin) and [`InputSettings.defaultDeadzoneMax`](xref:UnityEngine.InputSystem.InputSettings.defaultDeadzoneMax).

## Using gamepads for mouse input

To use a gamepad for driving mouse input, refer to the sample called Gamepad Mouse Cursor. To access the sample, open the Package Manager window, and select the Input System package. Then select the Samples tab. The sample demonstrates how to set up gamepad input to drive a virtual mouse cursor.

You can also use the [`VirtualMouseInput`](xref:UnityEngine.InputSystem.UI.VirtualMouseInput) component to control the hardware or software cursor. For more information, refer to [`VirtualMouseInput` component](virtual-mouse-ui-cursor-control.md).
