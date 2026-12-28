---
uid: input-system-get-action-references
---

# Get references to actions in scripts

Find actions by name or reference them in the Inspector window, so you can read their values in your scripts.

To read an action in a script, you need a reference to the action. You can find the action by name with the [`FindAction`](xref:UnityEngine.InputSystem.InputActionAsset.FindAction*) method, or assign it in the **Inspector** window with an [`InputActionReference`](xref:UnityEngine.InputSystem.InputActionReference) field.

Finding actions by name needs no setup in the **Inspector** window, but you must update your code if you rename an action. A reference from the **Inspector** window still works if you rename the action, and you can select a different action without changing your code.

After you get a reference, you can read the action's value every frame, a technique called [polling](polling-actions.md), or [set callbacks on the action](set-callbacks-on-actions.md).

The Input System enables the actions in the project-wide actions asset automatically. If you use actions from a different action asset, enable them before you read them. For more information, refer to [Enable actions](enable-actions.md).

## Find actions by name

[`InputSystem.actions`](xref:UnityEngine.InputSystem.InputSystem.actions) is the project-wide actions asset. To find actions in a different asset, call `FindAction` on a reference to that [`InputActionAsset`](xref:UnityEngine.InputSystem.InputActionAsset) instead.

To find actions by name and read their values in a script:

1. From the main menu, select **Assets** > **Create** > **Scripting** > **MonoBehaviour Script**.
1. Name the script `Example.cs` and open it.
1. To use the Input System API in the rest of your script, add the Input System's `using` directive to the top of your script:

    [!code-cs[using](../DocCodeSamples.Tests/UsingActionsWorkflowExamples.cs#using)]

1. In your class, create a variable of type `InputAction` for each action that you want to use in your script. A useful naming convention is to add `Action` to the name of the action. For example:

    [!code-cs[InputAction_variables](../DocCodeSamples.Tests/UsingActionsWorkflowExamples.cs#InputAction_variables)]

1. In your `Start` method, use `FindAction` to find each action, and store the reference in its variable. Don't call `FindAction` in your `Update` method, because it performs a string-based lookup, which might affect performance. For example:

    [!code-cs[FindAction](../DocCodeSamples.Tests/UsingActionsWorkflowExamples.cs#FindAction)]

1. In your `Update` method, read the values of your action variables.

    The way you read a value depends on the action's value type. For example, some actions return a 1D or 2D axis value, and others return a Boolean value. In this example, the **Move** action returns a 2D axis, and the **Jump** action returns a Boolean.

    [!code-cs[ReadActionValues](../DocCodeSamples.Tests/UsingActionsWorkflowExamples.cs#ReadActionValues)]

1. Attach the script to a GameObject, then enter Play mode.

When you enter Play mode, the script reads the values of the **Move** and **Jump** actions every frame. If it doesn't, check the following:

- If `FindAction` returns `null`, the project-wide asset has no action with the name you specified. Check the action's name in the [Input Actions Editor](input-actions-editor-window-reference.md).
- If calling `FindAction` throws a `NullReferenceException`, `InputSystem.actions` is `null` because no action asset is assigned as project-wide. For more information, refer to [Assign an existing action asset as project-wide](assign-project-wide-actions.md).

The following example script combines all these steps:

[!code-cs[fullexample](../DocCodeSamples.Tests/UsingActionsWorkflowFullExample.cs)]

## Reference actions in the Inspector

To reference actions in the **Inspector** window and read their values:

1. Create a MonoBehaviour script, then add the Input System's `using` directive to the top of the script.
1. In your script, create a public field of type `InputActionReference` for each action that you want to use. For example:

    [!code-cs[InputActionReference_fields](../DocCodeSamples.Tests/UsingActionsWorkflowReferences.cs#InputActionReference_fields)]

1. In your `Update` method, read the value of each action through the `action` property of its reference. For example:

    [!code-cs[InputActionReference_read](../DocCodeSamples.Tests/UsingActionsWorkflowReferences.cs#InputActionReference_read)]

1. Attach the script to a GameObject.
1. In the **Inspector** window, select the object picker (⊙) next to each field, and select the action that you want, such as **Player/Move**.
1. Enter Play mode.

When you enter Play mode, the script reads the values of the actions that you selected every frame. If a field has no action assigned, reading it throws a `NullReferenceException`.

## Additional resources

- [Actions workflow](using-actions-workflow.md)
- [Input System workflows comparison](workflows-comparison.md)
- [Polling actions](polling-actions.md)
- [Set callbacks on actions](set-callbacks-on-actions.md)
- [Enable actions](enable-actions.md)
