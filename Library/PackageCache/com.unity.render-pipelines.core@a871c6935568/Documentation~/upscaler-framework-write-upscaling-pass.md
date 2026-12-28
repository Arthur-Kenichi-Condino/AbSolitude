---
uid: um-srp-upscaler-framework-write-upscaling-pass
---

# Write the upscaling pass of a custom upscaler

Create per-camera contexts for a temporal upscaler, and record the render graph pass that upscales the image of each camera.

The upscaling pass is the render graph pass that turns the low-resolution image of a camera into the upscaled output. The render pipeline calls the upscaler every frame for each camera, and passes it the inputs for that camera. A temporal upscaler also needs a per-camera context, which stores the history of each camera between frames.

The code examples on this page show the parts of an upscaling pass, but they aren't a complete upscaler. For example, the upscaling pass uses a compute shader that you write yourself. For complete upscalers, refer to the following files in the SRP Core package:

- `Runtime/STP/STPIUpscaler.cs`: A temporal upscaler written in C#.
- `Runtime/Upscaling/FSR/FSR2IUpscaler.cs`: A temporal upscaler that uses a native plug-in.

## Prerequisites

- An upscaler class that's registered with the upscaler framework. For more information, refer to [Create a custom upscaler](upscaler-framework-create-custom-upscaler.md).
- If your upscaler uses a native plug-in, the plug-in is in your project. For more information, refer to [Native plug-ins](xref:um-native-plugins).

## Create a per-camera context

A temporal upscaler stores the history of each camera between frames in a per-camera context. The framework calls the `CreateContext` method of the upscaler when a camera needs a new context, and calls the `Cleanup` method of the context when the context is no longer valid or no camera uses it. The upscaler must not create, store, or release contexts outside these methods. If your upscaler is spatial, skip this section.

To create a per-camera context:

1. Create a class that implements the [`IUpscalerContext`](xref:UnityEngine.Rendering.IUpscalerContext) interface.
2. In the constructor, set the `createdForDisplayResolution` property to the display resolution, and store the context creation settings from the options.
3. Add a `lastUsedFrame` property that has `get` and `set` accessors. The framework sets this property every frame.
4. Implement the `IsValidForOptions` method. Return `false` if a context creation setting in the options is different from the setting the context was created with. Don't return `false` for changes to per-frame settings.
5. Implement the `Cleanup` method to release the resources of the context, for example history textures.
6. In the `CreateContext` method of your upscaler class, return a new instance of the context class.

For example:

```csharp
using UnityEngine;
using UnityEngine.Rendering;

public class ExampleUpscalerContext : IUpscalerContext
{
    public ExampleUpscalerContext(ExampleUpscalerOptions options,
        Vector2Int displayResolution)
    {
        createdForDisplayResolution = displayResolution;
        createdWithQuality = options.qualityMode;
    }

    public Vector2Int createdForDisplayResolution { get; }

    public int lastUsedFrame { get; set; }

    public ExampleQuality createdWithQuality { get; }

    public bool IsValidForOptions(UpscalerOptions options)
    {
        // Only a change to the quality mode needs a new context.
        ExampleUpscalerOptions exampleOptions =
            options as ExampleUpscalerOptions;
        return exampleOptions != null &&
            exampleOptions.qualityMode == createdWithQuality;
    }

    public void Cleanup(CommandBuffer cmd)
    {
        // Release the history textures of the context here.
    }
}
```

The `Cleanup` method receives a command buffer, which the render pipeline executes after the method returns. A context that uses only Unity resources can release them directly and ignore the command buffer. A context that owns GPU resources in a native plug-in can record a plug-in event into the command buffer, so the plug-in releases the resources on the render thread after the GPU finishes with them.

### Use a context for a native plug-in

If your upscaler uses a native plug-in, derive the context from [`PluginUpscalerContext<TNativeContext, TOptions>`](xref:UnityEngine.Rendering.PluginUpscalerContext`2) instead of implementing `IUpscalerContext` yourself. The base class tracks the display resolution, checks that the options have the correct type, and releases the native context when the framework cleans up the context.

To create a context for a native plug-in:

1. Create a class that derives from `PluginUpscalerContext<TNativeContext, TOptions>`, where `TNativeContext` is the context type of your plug-in and `TOptions` is your options class.
2. In the constructor, pass the display resolution to the base constructor, and store the context creation settings from the options.
3. Implement the `ValidateOptions` method. Return `false` if a context creation setting is different from the setting the context was created with.
4. Implement the `DestroyNativeContext` method to destroy the native context with your plug-in.
5. Add a method that creates the native context the first time the upscaler needs it, and stores it in the `m_NativeContext` field. Call this method from the render function of the upscaling pass, where a command buffer is available.

For an example, refer to the `FSR2UpscalerContext` class in `Runtime/Upscaling/FSR/FSR2IUpscaler.cs` in the SRP Core package.

## Record the upscaling pass

The render pipeline calls the `RecordRenderGraph` method of the active upscaler every frame. The method reads the inputs for the current camera from an [`UpscalingIO`](xref:UnityEngine.Rendering.UpscalingIO) object, records the upscaling pass, and returns the upscaled output.

To record the upscaling pass:

1. In the `RecordRenderGraph` method of your upscaler class, get the inputs for the current camera with `frameData.Get<UpscalingIO>()`.
2. If the upscaler is temporal, cast the `context` field to your context type. If the context is `null`, return without changing the `cameraColor` field, so that the render pipeline keeps the original color texture.
3. Create the output texture at the display resolution, which is in the `postUpscaleResolution` field.
4. Add a render graph pass that runs the upscaler. Choose the type of pass based on how the upscaler runs:
    - If the upscaler uses a compute shader, add a compute pass with `AddComputePass`.
    - If the upscaler uses a pixel shader, add a raster render pass with `AddRasterRenderPass`, and set the output texture as the render attachment of the pass with `SetRenderAttachment`. For more information, refer to [Write a render pass using the render graph system](render-graph-write-render-pass.md).
    - If the upscaler calls a native plug-in, add an unsafe pass with `AddUnsafePass`. The plug-in needs a `CommandBuffer`, and only an unsafe pass gives the render function access to one. For more information, refer to [Use the CommandBuffer interface in a render graph](render-graph-unsafe-pass.md).
5. Declare the input textures the pass reads, for example `cameraColor`, `cameraDepth`, and `motionVectorColor`, and the output texture it writes.
6. Read the per-frame settings from the `options` field, and cast them to your options class.
7. In the render function, run the upscaler at the render resolution of the current frame, which is in the `preUpscaleResolution` field.
8. After the pass, set the `cameraColor` field to the output texture, so that the next pass in the render pipeline uses the upscaled image.

For example:

```csharp
class ExamplePassData
{
    public TextureHandle colorInput;
    public TextureHandle depth;
    public TextureHandle motionVectors;
    public TextureHandle colorOutput;
    public ComputeShader shader;
    public int kernel;
    public Vector2Int dispatchSize;
    public float sharpness;
}

// The compute shader that performs the upscaling.
ComputeShader m_UpscaleShader;

public override void RecordRenderGraph(RenderGraph renderGraph,
    ContextContainer frameData)
{
    UpscalingIO io = frameData.Get<UpscalingIO>();

    // Skip the pass if there's no context. The render pipeline keeps
    // the original color texture.
    ExampleUpscalerContext context =
        io.context as ExampleUpscalerContext;
    if (context == null)
    {
        return;
    }

    // Create the output texture at the display resolution, with a
    // fixed size that dynamic resolution doesn't scale.
    TextureDesc outputDesc = io.cameraColor.GetDescriptor(renderGraph);
    outputDesc.sizeMode = TextureSizeMode.Explicit;
    outputDesc.width = io.postUpscaleResolution.x;
    outputDesc.height = io.postUpscaleResolution.y;
    outputDesc.useDynamicScale = false;
    outputDesc.useDynamicScaleExplicit = false;
    // Compute shaders can't write to sRGB textures.
    outputDesc.format =
        GraphicsFormatUtility.GetLinearFormat(outputDesc.format);
    outputDesc.msaaSamples = MSAASamples.None;
    outputDesc.enableRandomWrite = true;
    outputDesc.name = "_ExampleUpscalerOutput";
    TextureHandle output = renderGraph.CreateTexture(outputDesc);

    ExampleUpscalerOptions options =
        io.options as ExampleUpscalerOptions;

    using (IComputeRenderGraphBuilder builder =
        renderGraph.AddComputePass("Example Upscaler",
            out ExamplePassData passData))
    {
        builder.UseTexture(io.cameraColor);
        builder.UseTexture(io.cameraDepth);
        builder.UseTexture(io.motionVectorColor);
        builder.UseTexture(output, AccessFlags.Write);

        passData.colorInput = io.cameraColor;
        passData.depth = io.cameraDepth;
        passData.motionVectors = io.motionVectorColor;
        passData.colorOutput = output;
        passData.shader = m_UpscaleShader;
        passData.kernel = m_UpscaleShader.FindKernel("Upscale");
        passData.sharpness = options != null && options.enableSharpening
            ? options.sharpness : 0.0f;

        // Dispatch at the render resolution of the current frame.
        passData.dispatchSize = new Vector2Int(
            CoreUtils.DivRoundUp(io.preUpscaleResolution.x, 8),
            CoreUtils.DivRoundUp(io.preUpscaleResolution.y, 8));

        builder.SetRenderFunc(
            (ExamplePassData data, ComputeGraphContext graphContext) =>
            {
                ComputeCommandBuffer cmd = graphContext.cmd;
                cmd.SetComputeTextureParam(data.shader, data.kernel,
                    "_InputColor", data.colorInput);
                cmd.SetComputeTextureParam(data.shader, data.kernel,
                    "_OutputColor", data.colorOutput);
                cmd.SetComputeFloatParam(data.shader, "_Sharpness",
                    data.sharpness);
                cmd.DispatchCompute(data.shader, data.kernel,
                    data.dispatchSize.x, data.dispatchSize.y, 1);
            });
    }

    // Pass the upscaled image to the next pass in the render pipeline.
    io.cameraColor = output;
}
```

Follow these guidelines when you record the pass:

- Don't store references to the `UpscalingIO` object, its arrays, or its texture handles after `RecordRenderGraph` returns.
- Pass the `subpixelJitter` value to your upscaler unchanged. The value is the jitter that the `CalculateJitter` method of your upscaler returned for the current frame, so don't recalculate it or change its sign.
- Create history textures and native buffers that store data at the render resolution with the size in the `maxPreUpscaleResolution` field, and use `preUpscaleResolution` only for the size of the current frame. This way, a change in the render resolution doesn't create the textures again. If your SDK requires the input size to be smaller than or equal to the output size, limit the allocation size to the display resolution.
- Create history textures that store the upscaled output at the display resolution, which is in the `postUpscaleResolution` field.
- If the upscaler can't run and you log a warning, limit how often you log it, because `RecordRenderGraph` runs every frame.

After you record the upscaling pass, the render pipeline runs the upscaler for each camera when the upscaler is active. To check that the pass runs and uses the correct textures, open the [**Render Graph Viewer**](xref:urp-render-graph-view) window.

## Additional resources

- [Create a custom upscaler](upscaler-framework-create-custom-upscaler.md)
- [Introduction to the upscaler framework](upscaler-framework-introduction.md)
- [Use the CommandBuffer interface in a render graph](render-graph-unsafe-pass.md)
- [Write a render pass using the render graph system](render-graph-write-render-pass.md)
