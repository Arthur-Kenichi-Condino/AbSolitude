---
uid: um-srp-upscaler-framework-custom-srp
---

# Integrate the upscaler framework into a custom render pipeline

Run the upscalers that are registered with the upscaler framework in your own Scriptable Render Pipeline (SRP).

Integrate the upscaler framework to let your custom render pipeline run any registered upscaler, including the upscalers in the SRP Core package and custom upscalers. The framework types are in the SRP Core package and don't depend on a specific render pipeline. Your render pipeline uses the following types:

- [`AlphaUpscaler`](xref:UnityEngine.Rendering.AlphaUpscaler)
- [`IUpscaler`](xref:UnityEngine.Rendering.IUpscaler)
- [`UpscalerOptions`](xref:UnityEngine.Rendering.UpscalerOptions)
- [`UpscalerRegistry`](xref:UnityEngine.Rendering.UpscalerRegistry)
- [`UpscalerResolutionInfo`](xref:UnityEngine.Rendering.UpscalerResolutionInfo)
- [`Upscaling`](xref:UnityEngine.Rendering.Upscaling)
- [`UpscalingIO`](xref:UnityEngine.Rendering.UpscalingIO)

The framework defines what an upscaler expects from the render pipeline, but your render pipeline provides the data. Each frame, your render pipeline chooses the render resolution, applies jitter, keeps the history of each camera, and fills in the inputs of the upscaler. The work depends on the upscalers you support:

- Spatial upscalers need the color texture, the render resolution, and the display resolution.
- Temporal upscalers need the same inputs as spatial upscalers, plus depth, motion vectors, and jitter. They also need the view and projection matrices of the current frame and of the two previous frames, so your render pipeline must keep this history for each camera.
- Upscalers with quality modes or resolution limits report a fixed render resolution or a range of render resolutions. Your render pipeline must read this information and render each camera at a resolution that matches it. The framework doesn't do this for you, so you write this logic in your render pipeline.

For a complete integration, refer to `Runtime/Passes/PostProcess/UpscalerPostProcessPass.cs` in the Universal Render Pipeline (URP) package.

## Prerequisites

- A custom render pipeline that uses the render graph system. For more information, refer to [Write a render pipeline with render graph](render-graph-writing-a-render-pipeline.md).
- If you want to support temporal upscalers, your render pipeline must render a depth texture and motion vectors for each camera.

## Create the upscaling system

The [`Upscaling`](xref:UnityEngine.Rendering.Upscaling) class creates the registered upscalers, keeps track of the active upscaler, and manages per-camera contexts and options. Create one instance when your render pipeline starts.

To create the upscaling system:

1. In your render pipeline asset, store a list of `UpscalerOptions` objects, and a list of the upscaler IDs that the project uses, in priority order. In the Unity Editor, you can call `UpscalerOptions.ValidateSerializedUpscalerOptionReferencesWithinRPAsset` to create an options subasset for each upscaler in the list, and remove the subassets the list no longer uses.
2. When your render pipeline is created, create an `Upscaling` object, and pass it the list of options from your render pipeline asset.
3. Call `SetActiveUpscalerToFirstSupported` with the list of upscaler IDs. This method activates the first upscaler in the list that runs on the current device.

For example:

```csharp
Upscaling m_Upscaling;

public ExampleRenderPipeline(ExampleRenderPipelineAsset asset)
{
    m_Upscaling = new Upscaling(asset.upscalerOptions);
    m_Upscaling.SetActiveUpscalerToFirstSupported(asset.upscalerIds);
}
```

To activate an upscaler directly, for example from a script, call `SetActiveUpscaler` with its upscaler ID. The method checks only that an upscaler with this ID is registered:

- If the upscaler is registered, the method activates it and returns `true`, even if the upscaler doesn't run on the current device.
- If no upscaler has this ID, the method leaves no upscaler active and returns `false`.

The `activeUpscaler` property returns the active upscaler, or `null` if no upscaler is active.

## Run the active upscaler for each camera

Each frame, your render pipeline runs the active upscaler once for each camera that uses upscaling. The upscaler reads all its inputs from an `UpscalingIO` object, which your render pipeline creates and fills in.

Your render pipeline passes the `UpscalingIO` object to the upscaler inside a `ContextContainer` object, which is the frame data that the `RecordRenderGraph` method of the upscaler receives. To add the `UpscalingIO` object to the frame data, call `Create<UpscalingIO>()` on your `ContextContainer` object, for example `frameData.Create<UpscalingIO>()`.

For each camera, complete the following procedures in order.

### Choose the render resolution

To choose the render resolution:

1. Get the options of the active upscaler with `GetGlobalOptions`, and set the `options` field of `UpscalingIO` to the result.
2. Call the `GetResolutionInfo` method of the upscaler with the display resolution and the options.
3. Choose the render resolution based on the `constraint` field of the result:
    - `Fixed`: Use the `qualityModeResolution` field, and ignore the render scale and dynamic resolution settings of your render pipeline.
    - `Range`: Use the render resolution from your own settings, limited to the `minResolution` and `maxResolution` fields.
    - `None`: Use the render resolution from your own settings.
4. Set the `preUpscaleResolution` field to the render resolution, the `postUpscaleResolution` field to the display resolution, and the `maxPreUpscaleResolution` field to the largest render resolution your dynamic resolution setting can use. Upscalers use the maximum render resolution to create their textures, so keep it the same from frame to frame.

For more information about how upscalers report the render resolution, refer to [Control the render resolution of a custom upscaler](upscaler-framework-render-resolution.md).

### Set up temporal upscaling

If the active upscaler is temporal, its `isTemporal` property returns `true`. Temporal upscalers need a per-camera context, jitter, and a mip bias. If the active upscaler is spatial, skip this procedure.

To set up temporal upscaling:

1. Get a per-camera context with `AcquireContext`, and set the `context` field of `UpscalingIO` to the result. Pass it an ID that's unique to the camera, followed by the upscaler, its options, and the display resolution.
2. Set the `frameIndex` field to a frame counter that your render pipeline increases each frame, and the `dynamicResolution` field to the type of dynamic resolution that's active, or `null`.
3. Call the `CalculateJitter` method of the upscaler with the frame index and the upscale ratio, which is the display resolution divided by the render resolution. The method returns the jitter for the current frame in its `jitter` output parameter. Apply this jitter to the projection matrix of the camera.
4. Set the `subpixelJitter` field to the jitter that `CalculateJitter` returned. If your render pipeline changes the jitter for its own calculations, for example by reversing its sign, set the field to the original value.
5. While the upscaler is active, set the global mip bias to the result of the `CalculateMipBias` method of the upscaler. If your render pipeline has its own temporal anti-aliasing, disable it.

### Record the upscaling pass

To record the upscaling pass:

1. Fill in the other fields of `UpscalingIO`, for example:
    - The color, depth, and motion vector textures.
    - The format and direction of the motion vectors.
    - The view and projection matrices, and the camera positions, of the current frame and the two previous frames.
    - The near and far planes, and the field of view.
    - The delta times, and whether to reset history.

    For the full list of fields, refer to [`UpscalingIO`](xref:UnityEngine.Rendering.UpscalingIO).
2. If the `reactiveMaskSource` property of the upscaler isn't `None` and the `enableReactiveMaskPass` property of the options is `true`, generate a reactive mask and set the `reactiveMask` field. The SRP Core package provides a shader for this in `UpscalerReactiveMaskResources`.
3. Store the current value of the `cameraColor` field, then call the `RecordRenderGraph` method of the upscaler with your render graph and the `ContextContainer` object.
4. Compare the `cameraColor` field with the value you stored in step 3. If the value hasn't changed, the upscaler didn't record a pass for this frame, for example because it has no valid context. In this case, the image is still at the render resolution, so upscale it with a method of your own render pipeline, for example a bilinear filter.
5. If the `supportsAlphaUpscaling` property of the upscaler returns `false` and your camera outputs alpha, call `AlphaUpscaler.Execute` to rebuild the alpha channel of the upscaled image.
6. Use the texture in the `cameraColor` field as the input of the next pass in your render pipeline.

## Release upscaler contexts

The `Upscaling` object stores the per-camera contexts that upscalers create. A context is no longer needed when the display resolution or the options change, or when its camera stops rendering. The `Upscaling` object doesn't release these contexts automatically. Your render pipeline must tell it to release them, once every frame and again when the render pipeline is disposed.

To release upscaler contexts:

1. Once per frame, call `CleanupExpiredContexts` with a command buffer, then execute the command buffer.
2. In the `Dispose` method of your render pipeline, call the `Dispose` method of the `Upscaling` object to release all the remaining contexts. Pass it a command buffer, then execute the command buffer immediately with `Graphics.ExecuteCommandBuffer`, because there's no render context to submit it to when the render pipeline shuts down.

For example:

```csharp
// Call once per frame. The context variable is the
// ScriptableRenderContext of the frame.
CommandBuffer cmd = CommandBufferPool.Get("Upscaler Cleanup");
m_Upscaling.CleanupExpiredContexts(cmd);
context.ExecuteCommandBuffer(cmd);
CommandBufferPool.Release(cmd);
```

After you integrate the upscaler framework, your render pipeline runs the active upscaler for each camera. To check that the upscaling pass runs and uses the correct textures, open the [**Render Graph Viewer**](xref:urp-render-graph-view) window.

## Additional resources

- [Create a custom upscaler](upscaler-framework-create-custom-upscaler.md)
- [Introduction to the upscaler framework](upscaler-framework-introduction.md)
- [Write a render pipeline with render graph](render-graph-writing-a-render-pipeline.md)
- [Write the upscaling pass of a custom upscaler](upscaler-framework-write-upscaling-pass.md)
