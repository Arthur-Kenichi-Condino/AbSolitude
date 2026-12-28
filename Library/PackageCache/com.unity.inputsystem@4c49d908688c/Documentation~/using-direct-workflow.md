---
uid: input-system-workflow-direct
---
# Direct device workflow

Follow this workflow to read device controls directly in your scripts, for prototypes and single-platform projects.

The direct device workflow is the simplest input workflow, but the least flexible. It bypasses the [Input Actions Editor](input-actions-editor-window-reference.md), so you don't get the features that come with [actions](Actions.md), such as bindings and rebinding. Use it for a quick implementation with one type of device. To support several types of input device or several platforms, use the [Actions workflow](using-actions-workflow.md) instead. To compare the workflows, refer to [Input System workflows comparison](workflows-comparison.md).

To read input directly from devices, complete the following task.

## Read device controls in your scripts

To read device controls in a script:

1. Get a reference to a device, such as the current gamepad with [`Gamepad.current`](xref:UnityEngine.InputSystem.Gamepad.current). For instructions, refer to [Read devices directly](read-devices-directly.md).
1. Read the values of its [controls](controls.md) in your `Update` method.
    For example, read the left stick with `leftStick.ReadValue()`, or check the right trigger with `rightTrigger.wasPressedThisFrame`. You can use the same approach for other device types, such as the [keyboard](xref:UnityEngine.InputSystem.Keyboard) or the [mouse](xref:UnityEngine.InputSystem.Mouse).

To open a sample scene that uses this workflow:

1. In the **Package Manager** window, select the Input System package.
1. Import the **Simple Demo** sample.
1. Open the `SimpleDemo_UsingState` scene.

**Note**: This sample requires the Universal Render Pipeline (URP) package.

## Additional resources

- [Input System workflows](Workflows.md)
- [Input System workflows comparison](workflows-comparison.md)
- [Read devices directly](read-devices-directly.md)
- [Supported devices reference](supported-devices-reference.md)
