---
uid: input-system-workflow-project-wide-actions
---
# Actions workflow

Follow this workflow to read user input in your scripts through actions that you configure in the Input Actions Editor.

The actions workflow is the recommended workflow for most applications. With actions, you can use action maps, bindings, and [user rebinding at runtime](user-rebinding-runtime.md). However, this workflow doesn't provide built-in support for local multiplayer with multiple devices. For local multiplayer, use the [Actions and Player Input component workflow](using-playerinput-workflow.md) instead.

For an overview of all workflows, refer to [Input System workflows](Workflows.md). To compare them, refer to [Input System workflows comparison](workflows-comparison.md).

To read user input through actions, complete the following tasks:

1. [Configure actions in the Input Actions Editor](#configure-actions-in-the-input-actions-editor).
1. [Get references to your actions](#get-references-to-your-actions).
1. [Read action values in your scripts](#read-action-values-in-your-scripts).

## Configure actions in the Input Actions Editor

[Actions](Actions.md) represent what users can do in your application, such as **Move** and **Jump**. [Bindings](bindings.md) connect each action to one or more device controls, such as a stick on a gamepad, a key on a keyboard, or a button on an XR controller.

Set up actions and their bindings in the Input Actions Editor. To open the editor, go to **Edit** > **Project Settings** > **Input System Package**. The **Input Actions** section contains the editor.

To start using actions, create and assign the default [project-wide actions](about-project-wide-actions.md). For instructions, refer to [Create and assign a default project-wide actions asset](create-project-wide-actions.md).

The default actions, such as **Move** and **Jump**, read input from most types of input device, including keyboards, mice, gamepads, touchscreens, and XR controllers. In many cases, you can start scripting with the default actions instead of defining your own. For a list of the default actions, refer to [The default project-wide actions](default-actions.md).

![The Input Actions Editor in the Project Settings window.](./Images/ProjectSettingsInputActionsSimpleShot.png)

To add or change actions, refer to [Create, edit and delete actions](create-edit-delete-actions.md). To change how actions connect to device controls and respond to input, refer to [Configure actions](configure-actions.md).

## Get references to your actions

To read an action in a script, first get a reference to the action. Store the reference in a variable or field, so that you don't need to look up the action every frame. Use one of the following methods.

### Find actions by name

Call [`FindAction`](xref:UnityEngine.InputSystem.InputActionAsset.FindAction*) on [`InputSystem.actions`](xref:UnityEngine.InputSystem.InputSystem.actions) with the action's name, for example in your `Start` method. This method needs no setup in the **Inspector** window, but you must update your code if you rename the action. For instructions, refer to [Get references to actions in scripts](get-action-references.md#find-actions-by-name).

### Reference actions in the Inspector

Add a public [`InputActionReference`](xref:UnityEngine.InputSystem.InputActionReference) field to your script, then select the action in the **Inspector** window. The reference still works if you rename the action, and you can select a different action without changing your code. For instructions, refer to [Reference actions in the Inspector](get-action-references.md#reference-actions-in-the-inspector).

## Read action values in your scripts

The Input System enables the actions in the project-wide actions asset automatically, in Play mode and in builds. If you use actions from a different asset, enable them before you read them. For instructions, refer to [Enable actions](enable-actions.md).

After you get a reference to an enabled action, read its value in one of the following ways.

### Poll action values

In your `Update` method, read the action's current value every frame, with the method that matches the action's type. For example, use `ReadValue<Vector2>()` for a 2D axis, or `IsPressed()` for a button. Use polling for input that changes continuously, such as movement. For instructions, refer to [Polling actions](polling-actions.md).

### Set callbacks on actions

Attach methods to the action's `started`, `performed`, and `canceled` callbacks, so that the Input System calls your code when the input happens. Use callbacks for input that happens once, such as a jump. For instructions, refer to [Set callbacks on actions](set-callbacks-on-actions.md).

## Additional resources

- [Input System workflows](Workflows.md)
- [Input System workflows comparison](workflows-comparison.md)
- [Actions](Actions.md)
- [Get references to actions in scripts](get-action-references.md)
- [The default project-wide actions](default-actions.md)
- [Input Actions Editor references](actions-editor.md)
- [Interactions](Interactions.md)
