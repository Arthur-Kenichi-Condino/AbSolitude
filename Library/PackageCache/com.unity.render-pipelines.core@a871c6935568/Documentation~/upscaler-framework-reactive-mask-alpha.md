---
uid: um-srp-upscaler-framework-reactive-mask-alpha
---

# Support reactive masks and alpha output in a custom upscaler

Use a reactive mask to improve how a temporal upscaler handles transparent and animated surfaces, and choose whether your upscaler or the render pipeline reconstructs the alpha channel.

A reactive mask marks the pixels where a temporal upscaler should rely less on information from previous frames, for example transparent surfaces or animated textures that have no reliable motion vectors. Using a reactive mask reduces ghosting on these surfaces. The render pipeline generates the reactive mask, and your upscaler declares which type of mask it reads.

The alpha channel of the upscaled image matters when the camera outputs alpha, for example to composite the image over other content. Most upscalers reconstruct only the color channels, so the render pipeline rebuilds the alpha channel after the upscaling pass unless your upscaler declares that its alpha output is valid.

URP and HDRP generate the reactive mask and rebuild the alpha channel for you. The SRP Core package provides only the shared definitions and resources, so a custom render pipeline must do both itself. For more information, refer to [Integrate the upscaler framework into a custom render pipeline](upscaler-framework-custom-srp.md).

## Prerequisites

- An upscaler class that's registered with the upscaler framework. For more information, refer to [Create a custom upscaler](upscaler-framework-create-custom-upscaler.md).
- An upscaling pass in the `RecordRenderGraph` method of the upscaler class. For more information, refer to [Write the upscaling pass of a custom upscaler](upscaler-framework-write-upscaling-pass.md).

## Use a reactive mask

The render pipeline generates the reactive mask from the difference between the camera color before and after it renders transparent objects. It generates the mask only when the user enables the **Reactive Mask** setting in the upscaler options. This setting is disabled by default.

The render pipeline can provide the reactive mask in one of the following formats:

- Color: A single-channel texture at the render resolution, in `R8_UNorm` format. Higher values mean the pixel is more reactive.
- Stencil: A depth-stencil texture at the render resolution, where stencil bit `0x1` marks reactive pixels.

In URP, the reactive mask also requires you to enable **Opaque Texture** in the **Rendering** section of the URP asset, and set **Opaque Downsampling** to **None**. Otherwise, URP doesn't generate the mask, and logs a warning in the Unity Editor and in development builds.

To use a reactive mask in your upscaler:

1. In your upscaler class, override the `reactiveMaskSource` property to return `ReactiveMaskSource.Color` or `ReactiveMaskSource.Stencil`, depending on the format your upscaler reads.
2. In the options editor of your upscaler, override the `showsReactiveMaskGeneration` property to return `true`, so that the **Reactive Mask** settings appear in the **Inspector** window. For more information, refer to [Create a custom options editor for an upscaler](upscaler-framework-options-editor.md).
3. In the `RecordRenderGraph` method, check whether the `reactiveMask` field of `UpscalingIO` is valid. The mask is invalid when the user disables the **Reactive Mask** setting, or when the render pipeline can't generate the mask.
4. If the mask is valid, declare it as an input texture of the upscaling pass. Add a field for the mask to your pass data class, and pass the mask to your upscaler in the render function.

For example:

```csharp
public override ReactiveMaskSource reactiveMaskSource =>
    ReactiveMaskSource.Color;

public override void RecordRenderGraph(RenderGraph renderGraph,
    ContextContainer frameData)
{
    UpscalingIO io = frameData.Get<UpscalingIO>();

    using (IComputeRenderGraphBuilder builder =
        renderGraph.AddComputePass("Example Upscaler",
            out ExamplePassData passData))
    {
        // Declare the other input and output textures here.

        // Read the reactive mask only if the render pipeline
        // generated it.
        if (io.reactiveMask.IsValid())
        {
            builder.UseTexture(io.reactiveMask);
        }
        passData.reactiveMask = io.reactiveMask;

        // Set the render function here.
    }
}
```

To check that the upscaling pass reads the reactive mask, open the [**Render Graph Viewer**](xref:urp-render-graph-view) window and select the upscaling pass. The reactive mask texture appears as one of the inputs of the pass.

## Output a valid alpha channel

By default, the render pipeline rebuilds the alpha channel itself. When the camera outputs alpha, the render pipeline runs an extra pass after your upscaling pass, which rebuilds the alpha channel from the image before upscaling. For temporal upscalers, this pass also accumulates the alpha channel over several frames.

If your upscaler reconstructs the alpha channel correctly, override the `supportsAlphaUpscaling` property in your upscaler class to return `true`. The render pipeline then skips the extra pass. Return `true` only if the alpha channel of the output is valid. Otherwise, the camera outputs incorrect alpha values.

## Additional resources

- [Control the render resolution of a custom upscaler](upscaler-framework-render-resolution.md)
- [Introduction to the upscaler framework](upscaler-framework-introduction.md)
- [Write the upscaling pass of a custom upscaler](upscaler-framework-write-upscaling-pass.md)
