---
uid: um-srp-upscaler-framework-create-custom-upscaler
---

# Create a custom upscaler

Define an upscaler class and its options, and register the upscaler with the upscaler framework.

Create a custom upscaler to add your own upscaling technique, or a third-party upscaling SDK, to any render pipeline that uses the upscaler framework. After you register it, the upscaler is available in the Universal Render Pipeline (URP), the High Definition Render Pipeline (HDRP), and custom render pipelines that integrate the framework.

A custom upscaler consists of an upscaler class, an optional options class, and registration code. A temporal upscaler also needs a per-camera context class. For an explanation of how these parts work together, refer to [Introduction to the upscaler framework](upscaler-framework-introduction.md).

The code examples on this page show the parts of an upscaler, but they aren't a complete upscaler. For example, the upscaler class uses a context class that you create in [Write the upscaling pass of a custom upscaler](upscaler-framework-write-upscaling-pass.md). For complete upscalers, refer to the following files in the SRP Core package:

- `Runtime/STP/STPIUpscaler.cs`: A temporal upscaler written in C#.
- `Runtime/Upscaling/FSR/FSR2IUpscaler.cs`: A temporal upscaler that uses a native plug-in.

## Prerequisites

- A project that uses URP, HDRP, or a custom render pipeline that integrates the upscaler framework.

## Define the upscaler options

If your upscaler has settings that a project can change, for example a quality mode or a sharpness value, define an options class. The render pipeline asset stores the options, and the render pipeline passes them to the upscaler every frame. If your upscaler has no settings, skip this section.

Options belong to one of the following categories, depending on how the upscaler uses them:

- Context creation settings: Settings the upscaler uses when it creates a per-camera context, for example a quality mode. A change to one of these settings needs a new context.
- Per-frame settings: Settings the upscaler reads every frame, for example a sharpness value. A change to one of these settings doesn't need a new context.

To define the upscaler options:

1. Create a C# script with the same name as the options class, for example `ExampleUpscalerOptions.cs`.
2. In the script, create a class that derives from [`UpscalerOptions`](xref:UnityEngine.Rendering.UpscalerOptions).
3. Add a serialized field and a public property for each setting.

For example:

```csharp
using UnityEngine;
using UnityEngine.Rendering;

public enum ExampleQuality
{
    Quality,
    Balanced,
    Performance
}

public class ExampleUpscalerOptions : UpscalerOptions
{
    // Context creation setting.
    [SerializeField]
    ExampleQuality m_QualityMode = ExampleQuality.Quality;

    // Per-frame settings.
    [SerializeField]
    bool m_EnableSharpening = true;

    [SerializeField, Range(0.0f, 1.0f)]
    float m_Sharpness = 0.5f;

    public ExampleQuality qualityMode
    {
        get => m_QualityMode;
        set => m_QualityMode = value;
    }

    public bool enableSharpening
    {
        get => m_EnableSharpening;
        set => m_EnableSharpening = value;
    }

    public float sharpness
    {
        get => m_Sharpness;
        set => m_Sharpness = value;
    }
}
```

## Define the upscaler class

The upscaler class describes the upscaler to the framework and records its render graph pass. The framework creates one instance of the class and shares it between all cameras, so the class must not store per-camera or per-frame data.

To define the upscaler class:

1. Create a class that derives from [`AbstractUpscaler`](xref:UnityEngine.Rendering.AbstractUpscaler).
2. Add a constructor that has no parameters. The framework uses this constructor to create the upscaler.
3. Override the `upscalerId` property to return a unique, stable ID, and the `name` property to return the display name.
4. Override the `isTemporal` property. Return `true` if the upscaler uses information from previous frames.
5. Override the `supportsSharpening` property. Return `true` if the upscaler sharpens its output, so that the render pipeline doesn't sharpen the image a second time.
6. Override the `isSupportedOnDevice` property to return whether the upscaler runs on the current device. A render pipeline can check this property when it chooses an upscaler. For example, URP uses it to skip upscalers in the **Upscaler Priority** list that the device doesn't support. Check device support once, for example in the constructor, and return the cached result.
7. If the upscaler is temporal, override the `CreateContext` method to return a new per-camera context. For more information, refer to [Write the upscaling pass of a custom upscaler](upscaler-framework-write-upscaling-pass.md).
8. If the upscaler is temporal, override the `CalculateJitter` method to return the jitter that the upscaler requires, for example the jitter sequence that its SDK specifies. Each frame, the render pipeline calls this method, applies the jitter to the projection of the camera, and passes the same jitter back to the upscaler in the `subpixelJitter` field of `UpscalingIO`. The default implementation returns a generic jitter sequence, which might not match what your upscaler expects.
9. Override the `RecordRenderGraph` method. You add the upscaling pass to this method later, in [Write the upscaling pass of a custom upscaler](upscaler-framework-write-upscaling-pass.md).

For example:

```csharp
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;

public class ExampleUpscaler : AbstractUpscaler
{
    public static readonly string registeredId = "example.upscaler";
    public static readonly string registeredName = "Example Upscaler";

    bool m_IsSupported;

    public ExampleUpscaler()
    {
        // Check device support once, and cache the result.
        m_IsSupported = CheckDeviceSupport();
    }

    public override string upscalerId => registeredId;
    public override string name => registeredName;
    public override bool isSupportedOnDevice => m_IsSupported;
    public override bool isTemporal => true;
    public override bool supportsSharpening => true;

    public override IUpscalerContext CreateContext(
        UpscalerOptions options, Vector2Int displayResolution)
    {
        ExampleUpscalerOptions exampleOptions =
            options as ExampleUpscalerOptions;
        if (!m_IsSupported || exampleOptions == null)
        {
            return null;
        }
        return new ExampleUpscalerContext(exampleOptions,
            displayResolution);
    }

    public override void RecordRenderGraph(RenderGraph renderGraph,
        ContextContainer frameData)
    {
        // Record the upscaling pass here.
    }

    static bool CheckDeviceSupport()
    {
        // Replace with a check of the graphics API, GPU, or plug-in.
        return SystemInfo.supportsComputeShaders;
    }
}
```

`AbstractUpscaler` provides default values for the other properties and methods of the [`IUpscaler`](xref:UnityEngine.Rendering.IUpscaler) interface, for example a default jitter sequence and a default mip bias. Override them only if your upscaler needs different behavior.

## Register the upscaler

Register the upscaler so that the framework can create it. Register it both in the Unity Editor and in Players, because the Editor clears the registry each time it reloads scripts.

To register the upscaler:

1. Create a static class.
2. In the Editor, call your registration method from a static constructor, and add the [`InitializeOnLoad`](xref:UnityEditor.InitializeOnLoadAttribute) attribute to the class.
3. In Players, call your registration method from a static method that has the [`RuntimeInitializeOnLoadMethod`](xref:UnityEngine.RuntimeInitializeOnLoadMethodAttribute) attribute, with the load type set to `BeforeSceneLoad`.
4. In the registration method, call [`UpscalerRegistry.Register`](xref:UnityEngine.Rendering.UpscalerRegistry) with the upscaler class, the options class, the upscaler ID, and the display name.

For example:

```csharp
using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_EDITOR
using UnityEditor;
#endif

#if UNITY_EDITOR
[InitializeOnLoad]
#endif
static class RegisterExampleUpscaler
{
    // Register the upscaler in the Editor after each script reload.
    static RegisterExampleUpscaler()
    {
        Register();
    }

    // Register the upscaler in a Player before the first scene loads.
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void InitRuntime()
    {
        Register();
    }

    static void Register()
    {
        UpscalerRegistry.Register<ExampleUpscaler, ExampleUpscalerOptions>(
            ExampleUpscaler.registeredId,
            ExampleUpscaler.registeredName);
    }
}
```

If your upscaler has no options class, call `UpscalerRegistry.Register<ExampleUpscaler>` with only the upscaler ID and the display name.

Registering the same upscaler more than once doesn't cause a problem. The framework logs an error if the upscaler ID is empty, if another upscaler class already uses the same ID, or if the `upscalerId` property returns a different ID from the one you register.

After you register the upscaler, it's available in render pipelines that use the upscaler framework. For example, in URP, the upscaler appears in the menu that opens when you select **Add** (**+**) under **Upscaler Priority**, in the **Quality** section of the URP asset.

Next, [write the upscaling pass of the upscaler](upscaler-framework-write-upscaling-pass.md) so that it upscales the image of each camera.

## Additional resources

- [Introduction to the upscaler framework](upscaler-framework-introduction.md)
- [Write a render pass using the render graph system](render-graph-write-render-pass.md)
- [Write the upscaling pass of a custom upscaler](upscaler-framework-write-upscaling-pass.md)
