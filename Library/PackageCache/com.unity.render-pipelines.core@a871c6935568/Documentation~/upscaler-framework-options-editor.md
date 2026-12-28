---
uid: um-srp-upscaler-framework-options-editor
---

# Create a custom options editor for an upscaler

Choose which upscaler options appear in the Inspector window of the render pipeline asset, and how they appear.

The **Inspector** window of the render pipeline asset uses an options editor to display the options of each upscaler. The options editor draws the settings that the upscaler framework provides, for example **Resolution Mode** and **Reactive Mask**, followed by the settings of your options class. The base class, `UpscalerOptionsEditor`, hides the framework settings by default, because not every upscaler uses them.

In the Universal Render Pipeline (URP), the options of an upscaler appear only if the upscaler has a custom options editor. Without one, the upscaler appears in the **Upscaler Priority** list of the URP asset, but URP displays no options for it.

## Prerequisites

- An upscaler that's registered with the upscaler framework together with an options class. For more information, refer to [Create a custom upscaler](upscaler-framework-create-custom-upscaler.md).

## Create the options editor

To create a custom options editor:

1. In an `Editor` folder of your project, create a C# script with the same name as the editor class, for example `ExampleUpscalerOptionsEditor.cs`. For more information about `Editor` folders, refer to [Reserved folder name reference](xref:um-special-folders).
2. In the script, create a class that derives from `UpscalerOptionsEditor`, and add the [`CustomEditor`](xref:UnityEditor.CustomEditor) attribute with the type of your options class.
3. If your upscaler has quality modes, override the `showsResolutionMode` property to return `true`, so that the **Resolution Mode** setting appears. For more information, refer to [Control the render resolution of a custom upscaler](upscaler-framework-render-resolution.md).
4. If your upscaler reads a reactive mask, override the `showsReactiveMaskGeneration` property to return `true`, so that the **Reactive Mask** settings appear. For more information, refer to [Support reactive masks and alpha output in a custom upscaler](upscaler-framework-reactive-mask-alpha.md).
5. To control how the settings of your options class appear, override the `DrawOptions` method. By default, the method draws every serialized field of the options class. The base class updates the serialized object before it calls `DrawOptions`, and applies the changes afterwards. Don't call `serializedObject.Update` or `serializedObject.ApplyModifiedProperties` in `DrawOptions`.
6. If you override the `OnEnable` method, for example to find the serialized properties that `DrawOptions` uses, call `base.OnEnable` first.

The following example creates an options editor for the `ExampleUpscalerOptions` class from [Create a custom upscaler](upscaler-framework-create-custom-upscaler.md). The editor shows the **Resolution Mode** and **Reactive Mask** settings, and shows **Sharpness** only when **Enable Sharpening** is enabled.

```csharp
using UnityEditor;

[CustomEditor(typeof(ExampleUpscalerOptions))]
public class ExampleUpscalerOptionsEditor : UpscalerOptionsEditor
{
    // Show the framework settings that the upscaler uses.
    protected override bool showsResolutionMode => true;
    protected override bool showsReactiveMaskGeneration => true;

    SerializedProperty m_QualityMode;
    SerializedProperty m_EnableSharpening;
    SerializedProperty m_Sharpness;

    protected override void OnEnable()
    {
        base.OnEnable();
        m_QualityMode = serializedObject.FindProperty("m_QualityMode");
        m_EnableSharpening =
            serializedObject.FindProperty("m_EnableSharpening");
        m_Sharpness = serializedObject.FindProperty("m_Sharpness");
    }

    protected override void DrawOptions()
    {
        EditorGUILayout.PropertyField(m_QualityMode);
        EditorGUILayout.PropertyField(m_EnableSharpening);

        // Show the sharpness only when sharpening is enabled.
        if (m_EnableSharpening.boolValue)
        {
            EditorGUILayout.PropertyField(m_Sharpness);
        }
    }
}
```

After you create the options editor, URP displays the options of the upscaler below the **Upscaler Priority** list, in a section with the display name of the upscaler.

## Additional resources

- [Control the render resolution of a custom upscaler](upscaler-framework-render-resolution.md)
- [Create a custom upscaler](upscaler-framework-create-custom-upscaler.md)
- [Support reactive masks and alpha output in a custom upscaler](upscaler-framework-reactive-mask-alpha.md)
