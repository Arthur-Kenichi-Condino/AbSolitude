---
uid: um-srp-upscaler-framework-debug
---

# Debug and test a custom upscaler

Check that your upscaler runs, reads the correct textures, and produces the correct output in different rendering situations.

After you write a custom upscaler, check that the render pipeline runs the upscaling pass, that the pass reads and writes the textures you expect, and that the output is correct. Then test the upscaler in the situations that commonly cause problems for upscalers, for example camera cuts and changes to the display resolution.

The tools on this page work with any render pipeline that uses the upscaler framework. Some examples use the Universal Render Pipeline (URP).

## Prerequisites

- An upscaler class that's registered with the upscaler framework. For more information, refer to [Create a custom upscaler](upscaler-framework-create-custom-upscaler.md).
- An upscaling pass in the `RecordRenderGraph` method of the upscaler class. For more information, refer to [Write the upscaling pass of a custom upscaler](upscaler-framework-write-upscaling-pass.md).
- A render pipeline that runs the upscaler. In URP, add the upscaler to the **Upscaler Priority** list in the **Quality** section of the URP asset. If the upscaler uses **Custom Scaling**, or has no **Resolution Mode** setting, set **Render Scale** to a value below 1.0.

## Check the textures of the upscaling pass

To check which textures the upscaling pass reads and writes, use the **Render Graph Viewer** window:

1. Go to **Window** > **Analysis** > **Render Graph Viewer**.
2. In the toolbar, select the camera that uses the upscaler.
3. Select the upscaling pass. The pass has the name you set when you add the pass in the `RecordRenderGraph` method, for example `Example Upscaler` in [Write the upscaling pass of a custom upscaler](upscaler-framework-write-upscaling-pass.md).
4. Check that the pass reads the camera color, depth, and motion vector textures that your upscaler needs, and writes the output texture.

If the pass doesn't appear, the render pipeline didn't run the upscaler. For more information, refer to [Analyze a render graph in URP](xref:urp-render-graph-view).

## Check the output of the upscaling pass

To check the output image and the resolution of the upscaling pass, use the **Frame Debugger** window:

1. Go to **Window** > **Analysis** > **Frame Debugger**.
2. Select **Enable**.
3. In the list of events, select the event of your upscaling pass.
4. Check that the size of the render target is the display resolution, and that the size of the input texture is the render resolution.

For more information, refer to [Debug a frame](xref:um-frame-debugger-debug).

If your upscaler uses a native plug-in, the **Frame Debugger** window doesn't display the work that the plug-in does on the GPU. To inspect the GPU work of the plug-in, capture a frame with RenderDoc. For more information, refer to [RenderDoc integration](xref:um-render-doc-integration).

## Test the upscaler

Test the upscaler in the following situations:

- If your upscaler has quality modes, each quality mode, with **Resolution Mode** set to **Quality Mode** and then to **Custom Scaling**.
- A change to the display resolution, for example when you resize the **Game** view. The framework creates a new per-camera context when the display resolution changes.
- A change to the upscaler options while the upscaler runs. The framework creates a new per-camera context when the options change.
- More than one camera that uses the upscaler at the same time. Each camera has its own per-camera context.
- A camera cut, for example when the camera moves instantly to a different position. A temporal upscaler must clear its history when the `resetHistory` field of `UpscalingIO` is `true`. In URP, set the `resetHistory` property of the [`UniversalAdditionalCameraData`](xref:UnityEngine.Rendering.Universal.UniversalAdditionalCameraData) component to clear the history.
- Transparent objects and animated textures, with the **Reactive Mask** setting enabled and disabled, if your upscaler reads a reactive mask.
- A camera that outputs alpha, if your upscaler declares that its alpha output is valid.
- A device that doesn't support the upscaler. Check that `isSupportedOnDevice` returns `false`, so that the render pipeline uses the next upscaler in the priority list instead.

URP logs some upscaler warnings only in the Unity Editor and in development builds. To display these warnings when you test in a Player, enable **Development Build** in the [**Build Profiles**](xref:um-build-profiles-reference) window before you build.

## Fix problems that the framework reports

The upscaler framework and the render pipeline log errors and warnings in the **Console** window when they find a problem with an upscaler. The following problems are common:

- The upscaler isn't registered correctly, for example because it has an empty upscaler ID or uses the same ID as another upscaler. To fix the registration, refer to [Create a custom upscaler](upscaler-framework-create-custom-upscaler.md).
- A temporal upscaler returns `null` from the `CreateContext` method, so the upscaler might not work. Make sure `CreateContext` returns a context, and that any native plug-in the upscaler uses is loaded. For more information, refer to [Write the upscaling pass of a custom upscaler](upscaler-framework-write-upscaling-pass.md).
- The upscaler declares both `UpscalerSupportedBuildTarget` and `UpscalerUnsupportedBuildTarget`. To fix the declaration, refer to [Declare the supported platforms of a custom upscaler](upscaler-framework-supported-platforms.md).

In the Unity Editor and in development builds, URP also logs a warning in the following situations:

- URP skips a temporal upscaler because the camera has **Allow Dynamic Resolution** enabled. For more information, refer to [Introduction to the upscaler framework](upscaler-framework-introduction.md).
- URP can't generate the reactive mask because **Opaque Texture** is disabled. For more information, refer to [Support reactive masks and alpha output in a custom upscaler](upscaler-framework-reactive-mask-alpha.md).
- URP changes the render resolution to keep it in the range that the upscaler reports. For more information, refer to [Control the render resolution of a custom upscaler](upscaler-framework-render-resolution.md).

## Additional resources

- [Analyze a render graph in URP](xref:urp-render-graph-view)
- [Debug a frame](xref:um-frame-debugger-debug)
- [RenderDoc integration](xref:um-render-doc-integration)
- [Write the upscaling pass of a custom upscaler](upscaler-framework-write-upscaling-pass.md)
