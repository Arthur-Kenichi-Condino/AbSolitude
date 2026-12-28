---
uid: um-srp-upscaler-framework-render-resolution
---

# Control the render resolution of a custom upscaler

Report the render resolution that your upscaler needs, so that the render pipeline renders each camera at a resolution the upscaler supports.

The render pipeline decides the render resolution of each camera, for example from a render scale or a dynamic resolution setting. If your upscaler needs a specific render resolution, for example because it has quality modes that each use a fixed resolution, or because its SDK supports only a limited range of resolutions, report this to the render pipeline. If your upscaler works at any render resolution, you don't need to do anything, because by default the upscaler leaves the render resolution to the render pipeline.

For more information about render resolution and display resolution, refer to [Introduction to the upscaler framework](upscaler-framework-introduction.md).

## Prerequisites

- An upscaler class that's registered with the upscaler framework. For more information, refer to [Create a custom upscaler](upscaler-framework-create-custom-upscaler.md).
- If your upscaler has quality modes, an options class that stores the quality mode. For more information, refer to [Create a custom upscaler](upscaler-framework-create-custom-upscaler.md).
- If your upscaler has quality modes, a custom options editor for the options class. For more information, refer to [Create a custom options editor for an upscaler](upscaler-framework-options-editor.md).

## Choose how the upscaler affects the render resolution

The upscaler reports the render resolution it needs in an [`UpscalerResolutionInfo`](xref:UnityEngine.Rendering.UpscalerResolutionInfo) object. Create the object with one of the following methods, depending on how the upscaler affects the render resolution:

- `UpscalerResolutionInfo.Fixed`: The upscaler sets the render resolution, for example to match a quality preset. The render pipeline ignores its own render scale and dynamic resolution settings.
- `UpscalerResolutionInfo.Range`: The render pipeline decides the render resolution, but must keep it between a minimum and a maximum resolution. Use this method if the upscaler has hard limits, for example a different supported range for each quality mode. If the minimum and maximum are the same, the upscaler doesn't constrain the render resolution.
- The default implementation in `AbstractUpscaler`: The upscaler doesn't constrain the render resolution, and the render pipeline decides it freely.

You can also set the `recommendedMinScale` field to the lowest render scale at which the upscaler produces good quality. Below this scale, the upscaler still runs, but the quality decreases. Render pipelines never limit the render resolution to this value.

## Report the render resolution

If your upscaler has quality modes, the upscaler options include a **Resolution Mode** setting. Users change this setting to choose what controls the render resolution: the quality mode, or the render pipeline. To find out which one the user chose, read the `resolutionMode` field of the options. The field has one of the following values:

- `UpscalerResolutionMode.QualityMode`: The quality mode sets the render resolution.
- `UpscalerResolutionMode.CustomScaling`: The render pipeline sets the render resolution, and the upscaler only applies its hard limits.

To report the render resolution of the upscaler:

1. In your upscaler class, override the `hasQualityMode` property to return `true`. This tells the render pipeline that your upscaler has quality modes, so the render pipeline uses the **Resolution Mode** setting.
2. Override the `GetResolutionInfo` method. The render pipeline calls this method with the display resolution and the current upscaler options, and uses the result to choose the render resolution.
3. In `GetResolutionInfo`, if the user selected the quality mode (`QualityMode`), calculate the render resolution for the current quality mode, and return it with `UpscalerResolutionInfo.Fixed`.
4. If the user selected custom scaling (`CustomScaling`), return the minimum and maximum render resolution your upscaler supports with `UpscalerResolutionInfo.Range`. If your upscaler supports any render resolution, return `base.GetResolutionInfo` instead, which leaves the render resolution to the render pipeline.
5. In the options editor of your upscaler, override the `showsResolutionMode` property to return `true`, so that the **Resolution Mode** setting appears in the **Inspector** window. For more information, refer to [Create a custom options editor for an upscaler](upscaler-framework-options-editor.md).

For example:

```csharp
// The lowest render scale that the upscaler supports.
const float k_MinScale = 0.5f;

public override bool hasQualityMode => true;

public override UpscalerResolutionInfo GetResolutionInfo(
    Vector2Int displayResolution, UpscalerOptions options)
{
    ExampleUpscalerOptions exampleOptions =
        options as ExampleUpscalerOptions;
    if (exampleOptions == null)
    {
        return base.GetResolutionInfo(displayResolution, options);
    }

    // Let the render pipeline set the render resolution,
    // within the range that the upscaler supports.
    if (exampleOptions.resolutionMode ==
        UpscalerResolutionMode.CustomScaling)
    {
        Vector2Int minResolution = new Vector2Int(
            Mathf.RoundToInt(displayResolution.x * k_MinScale),
            Mathf.RoundToInt(displayResolution.y * k_MinScale));
        return UpscalerResolutionInfo.Range(minResolution,
            displayResolution);
    }

    // Use a fixed render resolution for the quality mode.
    float scale = GetScaleForQuality(exampleOptions.qualityMode);
    Vector2Int renderResolution = new Vector2Int(
        Mathf.RoundToInt(displayResolution.x * scale),
        Mathf.RoundToInt(displayResolution.y * scale));
    return UpscalerResolutionInfo.Fixed(renderResolution);
}
```

In this example, with custom scaling, the upscaler supports render resolutions from half the display resolution up to the full display resolution. `GetScaleForQuality` is a method that you write to return the render scale of each quality mode, for example `0.5` for a performance mode. If your SDK calculates the render resolution for a quality mode, use the SDK instead.

The render pipeline calls `GetResolutionInfo` and decides the final render resolution. For example, URP uses the result as follows:

- With `Fixed`, URP renders at the reported resolution and ignores the **Render Scale** setting of the URP asset.
- With `Range`, URP limits the render resolution from the **Render Scale** setting to the reported range, and logs a warning in the Unity Editor and in development builds when it changes the resolution. URP doesn't apply the range when **Render Scale** is 1 or higher, because the upscaler doesn't upscale.
- With no constraint, the **Render Scale** setting decides the render resolution.

URP applies these rules only to game cameras that have **Allow Dynamic Resolution** disabled. It doesn't apply them to **Scene** view, preview, or reflection cameras.

## Additional resources

- [Create a custom upscaler](upscaler-framework-create-custom-upscaler.md)
- [Introduction to the upscaler framework](upscaler-framework-introduction.md)
- [Write the upscaling pass of a custom upscaler](upscaler-framework-write-upscaling-pass.md)
