---
uid: um-srp-upscaler-framework-supported-platforms
---

# Declare the supported platforms of a custom upscaler

Declare which build targets and graphics APIs your upscaler supports, so that users know where they can use it.

The upscaler framework provides two attributes that declare where an upscaler can run. The Universal Render Pipeline (URP) reads the attributes to display the supported platforms of each upscaler in the **Inspector** window of the URP asset.

The attributes are information for the Unity Editor only. They don't prevent the upscaler from running in a Player. To check at runtime whether the device supports your upscaler, override the [`isSupportedOnDevice`](xref:UnityEngine.Rendering.IUpscaler.isSupportedOnDevice) property. For more information, refer to [Create a custom upscaler](upscaler-framework-create-custom-upscaler.md).

## Prerequisites

- An upscaler class that's registered with the upscaler framework. For more information, refer to [Create a custom upscaler](upscaler-framework-create-custom-upscaler.md).

## Choose an attribute

Use one of the following attributes, depending on how many platforms your upscaler supports:

- [`UpscalerSupportedBuildTarget`](xref:UnityEngine.Rendering.UpscalerSupportedBuildTargetAttribute): Lists the build targets that the upscaler supports. The upscaler doesn't support any other build target, including build targets that later versions of Unity add. Use this attribute if your upscaler supports only a few platforms, for example because its SDK is available only on those platforms.
- [`UpscalerUnsupportedBuildTarget`](xref:UnityEngine.Rendering.UpscalerUnsupportedBuildTargetAttribute): Lists the build targets or graphics APIs that the upscaler doesn't support. The upscaler supports every other build target and graphics API, including build targets that later versions of Unity add. Use this attribute if your upscaler runs on most platforms.

If your upscaler declares neither attribute, it supports every build target and graphics API.

Use only one of the attributes in an upscaler class. If you use both, the upscaler framework logs an error when it registers the upscaler, and ignores the `UpscalerUnsupportedBuildTarget` attributes.

## Declare the supported platforms

To declare the supported platforms of your upscaler:

1. In the script of your upscaler class, add the `using UnityEditor;` directive in an `#if UNITY_EDITOR` block.
2. Above your upscaler class, add the attribute in an `#if UNITY_EDITOR` block, because the attributes exist only in the Unity Editor.
3. Pass the [build targets](xref:UnityEditor.BuildTarget) to the attribute. To declare the Windows platform, use `BuildTarget.StandaloneWindows`, which is the build target that the Windows platform uses.
4. To declare the [graphics APIs](xref:UnityEngine.Rendering.GraphicsDeviceType) of the build targets, set the `graphicsDeviceTypes` property of the attribute. If you don't set this property, `UpscalerSupportedBuildTarget` supports every graphics API on the build targets, and `UpscalerUnsupportedBuildTarget` excludes the build targets entirely.
5. If the graphics APIs are different for each build target, add a separate attribute for each set of build targets that use the same graphics APIs.

The following example declares an upscaler that supports only the Windows platform, with the Direct3D 12 or Vulkan graphics API:

```csharp
using UnityEngine.Rendering;
#if UNITY_EDITOR
using UnityEditor;
#endif

#if UNITY_EDITOR
[UpscalerSupportedBuildTarget(BuildTarget.StandaloneWindows,
    graphicsDeviceTypes = new[] { GraphicsDeviceType.Direct3D12,
        GraphicsDeviceType.Vulkan })]
#endif
public class ExampleUpscaler : AbstractUpscaler
{
    // The upscaler code.
}
```

The following example declares an upscaler that supports every platform except the Web platform, and every graphics API except OpenGL ES 3. If you set only the `graphicsDeviceTypes` property, the attribute applies to every build target.

```csharp
#if UNITY_EDITOR
[UpscalerUnsupportedBuildTarget(BuildTarget.WebGL)]
[UpscalerUnsupportedBuildTarget(
    graphicsDeviceTypes = new[] { GraphicsDeviceType.OpenGLES3 })]
#endif
public class ExampleUpscaler : AbstractUpscaler
{
    // The upscaler code.
}
```

## Check the supported platforms in URP

In the **Upscaler Priority** list of the URP asset, URP displays an icon next to each upscaler for each installed platform that the upscaler supports. To display the graphics APIs that the upscaler supports on a platform, hover your cursor over the icon of the platform. The tooltip compares the attribute of the upscaler with the **Graphics APIs** list in the **Player Settings** of the platform.

The icons also show the following problems:

- If the upscaler doesn't support one or more graphics APIs in the **Player Settings** of a platform, the platform icon has a warning badge.
- If the upscaler doesn't support any graphics API in the **Player Settings** of a platform, the platform icon is grayed out.
- If the upscaler isn't registered for the active build target, for example because its code compiles only for some build targets, URP displays a warning icon instead of the platform icons.

## Additional resources

- [Create a custom options editor for an upscaler](upscaler-framework-options-editor.md)
- [Create a custom upscaler](upscaler-framework-create-custom-upscaler.md)
- [Introduction to the upscaler framework](upscaler-framework-introduction.md)
