---
uid: um-srp-upscaler-framework-introduction
---

# Introduction to the upscaler framework

Understand how the upscaler framework registers upscalers, stores their settings, and runs them for each camera.

An upscaler renders a camera at a lower resolution, then reconstructs the image at the display resolution, so that rendering takes less GPU time. The upscaler framework is a set of APIs in the Scriptable Render Pipeline (SRP) Core package that manages every upscaler a render pipeline can use. The Universal Render Pipeline (URP) uses the framework to run its upscalers. The High Definition Render Pipeline (HDRP) uses it to run all upscalers except Deep Learning Super Sampling (DLSS), FidelityFX Super Resolution 2 (FSR2), and Spatial-Temporal Post-Processing (STP), which HDRP runs separately.

Each upscaler is registered with the framework, and has a stable upscaler ID and a separate display name. The framework creates one shared instance of each upscaler, and stores the data that changes between cameras in per-camera contexts. Upscaler settings are stored in options objects that the framework owns. Every upscaler works with two resolutions: the render resolution and the display resolution.

## How upscalers register

An upscaler is a C# class that implements the [`IUpscaler`](xref:UnityEngine.Rendering.IUpscaler) interface. Most upscalers derive from the [`AbstractUpscaler`](xref:UnityEngine.Rendering.AbstractUpscaler) class, which provides default behavior, so you override only what your upscaler needs.

Before a render pipeline can use an upscaler, the upscaler must be registered with the [`UpscalerRegistry`](xref:UnityEngine.Rendering.UpscalerRegistry) class. Registration records the following information:

- The upscaler class.
- The options class of the upscaler, if it has one.
- The upscaler ID.
- The display name.

An upscaler is usually registered each time the Unity Editor reloads scripts, and again when a Player starts. Registering the same upscaler more than once is expected.

When a render pipeline starts, the framework creates an instance of every registered upscaler. The render pipeline then chooses which upscaler to activate. For example, URP activates the first upscaler in its priority list that runs on the current device.

## Upscaler ID and display name

Each upscaler has the following names:

- Upscaler ID: A unique string that identifies the upscaler, for example `unity.stp`. Render pipeline assets save the upscaler ID to record which upscalers a project uses, and scripts use it to select an upscaler. The Editor doesn't display or translate the upscaler ID.
- Display name: The name the Editor displays for the upscaler, for example **Spatial-Temporal Post-Processing**.

Because render pipeline assets save the upscaler ID, keep it the same after you release your upscaler. If you change it, projects that use the upscaler can't find it. To keep the upscaler ID unique, start it with a prefix such as your company name, for example `vendor.product`.

## Shared upscaler instance

The framework creates one instance of each upscaler, and every camera uses that instance. As a result, an upscaler class doesn't store data that's specific to a camera or a frame. It can store data that's the same for every camera, for example the result of a check that the current device supports the upscaler.

Each frame, the render pipeline passes the inputs for the current camera to the upscaler in an [`UpscalingIO`](xref:UnityEngine.Rendering.UpscalingIO) object. The inputs include the color, depth, and motion vector textures of the camera, the render and display resolutions, the jitter, the per-camera context, and the options.

Because the framework creates the instance, an upscaler class needs a constructor that has no parameters.

## Per-camera contexts

A temporal upscaler combines information from previous frames, so it needs data that's specific to each camera, for example history textures or a context object from a native plug-in. The framework stores this data in an upscaler context, which is a class that implements the [`IUpscalerContext`](xref:UnityEngine.Rendering.IUpscalerContext) interface. A spatial upscaler uses only the current frame, so it doesn't need a context.

The upscaler creates and releases contexts, and the framework decides when to do so. The framework handles contexts as follows:

- The framework keeps one context for each combination of camera and upscaler.
- Each frame, the framework checks whether the context still matches the display resolution and the options of the upscaler. If it doesn't match, the framework releases the context and the upscaler creates a new one.
- If a camera stops using a context, the framework releases the context after a delay, so the resources of the context stay allocated for a short time after the camera stops rendering.

The upscaler decides which option changes need a new context. For example, an upscaler might need a new context when the quality mode changes, but not when the sharpness changes, because it can pass a new sharpness value to its shader each frame without recreating the context.

For upscalers that use a native plug-in, the [`PluginUpscalerContext<TNativeContext, TOptions>`](xref:UnityEngine.Rendering.PluginUpscalerContext`2) class provides a base context that tracks the display resolution, checks the options type, and releases the native context.

## Upscaler options

Upscaler options store the settings of an upscaler that a project can change, for example a quality mode or a sharpness value. The options of an upscaler are a class that derives from [`UpscalerOptions`](xref:UnityEngine.Rendering.UpscalerOptions), which is a `ScriptableObject`. An upscaler that has no settings doesn't need an options class.

The framework, not the upscaler, owns the options:

- The render pipeline asset stores the options of each upscaler as a subasset.
- All cameras use the same options.
- Each frame, the render pipeline passes the current options to the upscaler in `UpscalingIO`, so the upscaler always reads the latest values.

The `UpscalerOptions` base class also contains settings that the framework provides for all upscalers, for example the resolution mode and the reactive mask settings. Users edit the options in the **Inspector** window of the render pipeline asset.

## Render resolution and display resolution

An upscaler works with the following resolutions:

- Render resolution: The resolution the render pipeline renders the camera at, before upscaling.
- Display resolution: The resolution of the upscaled output, usually the resolution of the screen or the target texture.

The render pipeline decides the render resolution, for example from a render scale or a dynamic resolution setting. An upscaler can affect the render resolution in one of the following ways:

- Require one fixed render resolution, for example the resolution of a quality preset.
- Set a minimum and maximum render resolution that the render pipeline must stay within.
- Leave the render resolution to the render pipeline.

When dynamic resolution is active, the render resolution can change every frame, for example when a script changes the scale with the [`ScalableBufferManager`](xref:UnityEngine.ScalableBufferManager) API. In URP, temporal upscalers don't support dynamic resolution. If a camera has **Allow Dynamic Resolution** enabled, URP doesn't run a temporal upscaler for that camera.

`UpscalingIO` also provides the maximum render resolution, so an upscaler can create its textures once at that size instead of every time the render resolution changes.

## Additional resources

- [Dynamic resolution in HDRP](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@latest/index.html?subfolder=/manual/Dynamic-Resolution.html)
- [Render graph system in SRP Core](render-graph-system.md)
- [Upscaling resolution in URP with Spatial-Temporal Post-Processing](xref:um-change-resolution-scale-urp)
