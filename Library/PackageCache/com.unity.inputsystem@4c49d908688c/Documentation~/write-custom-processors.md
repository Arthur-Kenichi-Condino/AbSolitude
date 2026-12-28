---
uid: input-system-custom-processors
---

# Write custom processors

Create your own processors to change the values that bindings, actions, and controls produce.

You can use custom processors with [bindings](bindings.md), [actions](Actions.md), and [controls](controls.md) in the same way as the [built-in processors](built-in-processors.md), both in the **Input Actions Editor** window and in code.

To create a custom processor:

1. [Add a processor class](#add-a-processor-class).
1. [Register the processor with the Input System](#register-the-processor-with-the-input-system).
1. Optional: [Customize the Editor UI](#customize-the-editor-ui) for the processor.

## Add a processor class

Create a class that derives from [`InputProcessor<TValue>`](xref:UnityEngine.InputSystem.InputProcessor`1), and override the [`Process`](xref:UnityEngine.InputSystem.InputProcessor`1.Process*) method:

[!code-cs[myvalueprocessor](../DocCodeSamples.Tests/ProcessorsExamples.cs#myvalueprocessor)]

> [!IMPORTANT]
> Processors must be stateless, because they aren't part of the [input state](control-state.md) that the Input System keeps. Don't store values in a processor between calls to `Process`.

The public fields of a processor are its parameters, which you can set in the **Input Actions Editor** window or in code. Parameters must be primitive types, such as `float`, `int`, or `bool`, or enums. A parameter of an unsupported type, such as `Vector3`, causes the error `Don't know how to convert PrimitiveValue to 'Object'`. To use a vector as a parameter, add a separate parameter for each component. For example, the built-in [`ScaleVector3`](xref:UnityEngine.InputSystem.Processors.ScaleVector3Processor) processor has the parameters `x`, `y`, and `z`.

## Register the processor with the Input System

Call [`InputSystem.RegisterProcessor`](xref:UnityEngine.InputSystem.InputSystem.RegisterProcessor*) when your code loads, both in the Unity Editor and in builds. The following example registers the processor from a separate static class:

- `[InitializeOnLoad]` registers it in the Editor.
- `[RuntimeInitializeOnLoadMethod]` registers it in builds before the first scene loads.

[!code-cs[registernewprocessor](../DocCodeSamples.Tests/CustomProcessors.cs#registernewprocessor)]

> [!IMPORTANT]
> Register processors with `[InitializeOnLoad]` and `[RuntimeInitializeOnLoadMethod]`, not with the code lifecycle attributes that Unity 6.5 and later provide in the `Unity.Scripting.LifecycleManagement` namespace, such as `[OnCodeLoaded]`. The Input System initializes with `[InitializeOnLoad]` and `[RuntimeInitializeOnLoadMethod]`, so these attributes ensure that the Input System is ready when you call `RegisterProcessor`. For more information about the lifecycle attributes, refer to [Accessing the code lifecycle](https://docs.unity3d.com/6000.5/Documentation/Manual/programming-code-lifecycle.html) (Unity Manual).

The processor is now available in the [Input Actions Editor](input-actions-editor-window-reference.md). To add it in code, use its registered name. The Input System registers a processor under its class name without the `Processor` suffix, so `MyValueShiftProcessor` becomes `MyValueShift`. Names aren't case-sensitive. For example:

[!code-cs[inputactionwithprocessor](../DocCodeSamples.Tests/CustomProcessors.cs#inputactionwithprocessor)]

## Customize the Editor UI

To customize the UI for editing your processor, create a class that derives from [`InputParameterEditor<TObject>`](xref:UnityEngine.InputSystem.Editor.InputParameterEditor`1). The Input System finds the class automatically, so you don't need to register it.

Implement both of the following methods, because different parts of the Editor use different UI frameworks:

- [`OnDrawVisualElements`](xref:UnityEngine.InputSystem.Editor.InputParameterEditor.OnDrawVisualElements*): draws the UI in the **Input Actions Editor** window, which uses UI Toolkit. Add your controls to `root`, and call `onChangedCallback` whenever a value changes so that the editor saves it.
- [`OnGUI`](xref:UnityEngine.InputSystem.Editor.InputParameterEditor.OnGUI): draws the UI where the Editor uses IMGUI, such as `InputAction` fields in the **Inspector** window. Return early unless [`InputSettings.useIMGUIEditorForAssets`](xref:UnityEngine.InputSystem.InputSettings.useIMGUIEditorForAssets) is `true`. Otherwise, the **Input Actions Editor** window displays your controls twice.

[!code-cs[customizeUI](../DocCodeSamples.Tests/CustomProcessors.cs#customizeUI)]

## Additional resources

- [Introduction to processors](introduction-to-processors.md)
- [Built-in processors](built-in-processors.md)
- [Add processors to bindings and actions](add-processors-bindings-actions.md)
- [Add processors to controls](add-processors-controls.md)
