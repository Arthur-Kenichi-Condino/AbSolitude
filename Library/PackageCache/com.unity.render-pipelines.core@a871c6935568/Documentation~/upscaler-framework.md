---
uid: um-srp-upscaler-framework
---

# Upscaler framework

Create custom upscalers, and add upscaler support to a custom render pipeline.

The upscaler framework is a set of APIs in the Scriptable Render Pipeline (SRP) Core package that manages the upscalers a render pipeline uses. An upscaler renders a camera at a lower resolution, then reconstructs the image at the display resolution, so that rendering takes less GPU time.

The framework works with any render pipeline. The Universal Render Pipeline (URP) and the High Definition Render Pipeline (HDRP) use it to run upscalers, and you can also integrate it into your own render pipeline. To write an upscaler or integrate the framework, you need to know how to [create a custom render pipeline using the render graph system](render-graph-system-landing.md).

This information is for developers who write upscalers or render pipelines. To choose and configure an upscaler in a project, refer to [Upscaling resolution in URP with Spatial-Temporal Post-Processing](xref:um-change-resolution-scale-urp) or [Dynamic resolution in HDRP](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@latest/index.html?subfolder=/manual/Dynamic-Resolution.html).

| **Topic** | **Description** |
| :-------- | :-------------- |
| **[Introduction to the upscaler framework](upscaler-framework-introduction.md)** | Understand how the upscaler framework registers upscalers, stores their settings, and runs them for each camera. |
| **[Create a custom upscaler](upscaler-framework-create-custom-upscaler.md)** | Define an upscaler class and its options, and register the upscaler with the upscaler framework. |
| **[Write the upscaling pass of a custom upscaler](upscaler-framework-write-upscaling-pass.md)** | Create per-camera contexts for a temporal upscaler, and record the render graph pass that upscales the image of each camera. |
| **[Create a custom options editor for an upscaler](upscaler-framework-options-editor.md)** | Choose which upscaler options appear in the Inspector window of the render pipeline asset, and how they appear. |
| **[Control the render resolution of a custom upscaler](upscaler-framework-render-resolution.md)** | Report the render resolution that your upscaler needs, so that the render pipeline renders each camera at a resolution the upscaler supports. |
| **[Support reactive masks and alpha output in a custom upscaler](upscaler-framework-reactive-mask-alpha.md)** | Use a reactive mask to improve how a temporal upscaler handles transparent and animated surfaces, and choose whether your upscaler or the render pipeline reconstructs the alpha channel. |
| **[Declare the supported platforms of a custom upscaler](upscaler-framework-supported-platforms.md)** | Declare which build targets and graphics APIs your upscaler supports, so that users know where they can use it. |
| **[Debug and test a custom upscaler](upscaler-framework-debug.md)** | Check that your upscaler runs, reads the correct textures, and produces the correct output in different rendering situations. |
| **[Integrate the upscaler framework into a custom render pipeline](upscaler-framework-custom-srp.md)** | Run the upscalers that are registered with the upscaler framework in your own Scriptable Render Pipeline (SRP). |

## Additional resources

- [Creating a custom render pipeline](srp-custom.md)
- [Creating a custom render pipeline using the render graph system](render-graph-system-landing.md)
- [RTHandle system](rthandle-system.md)
