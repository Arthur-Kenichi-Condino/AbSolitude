# Use the upscaler framework in HDRP

Add upscalers built on the upscaler framework to the High Definition Render Pipeline (HDRP), and control their render resolution and options.

The upscaler framework is the system in the Scriptable Render Pipeline (SRP) Core package that manages the upscalers a render pipeline can use. Upscalers that register with the framework are called framework upscalers, for example upscalers from vendor packages or upscalers you write yourself. For information about how to write your own upscaler, refer to [Upscaler framework](https://docs.unity3d.com/Packages/com.unity.render-pipelines.core@latest?subfolder=/manual/upscaler-framework.html) in the SRP Core documentation.

HDRP runs framework upscalers alongside its built-in upscalers: NVIDIA Deep Learning Super Sampling (DLSS), AMD FidelityFX Super Resolution 2 (FSR2) and Spatial-Temporal Post-processing (STP). To exclude materials that use **Exclude From Temporal Upscalers and Anti Aliasing** from upscaling, use the built-in upscalers.

HDRP runs framework upscalers only through [dynamic resolution](Dynamic-Resolution.md). To use a framework upscaler, enable dynamic resolution on the HDRP asset and on each camera that uses the upscaler.

## Prerequisites

Before you add a framework upscaler, do the following:

1. Install the package that contains the upscaler, or add your own upscaler to the project.
2. Select your [HDRP asset](HDRP-Asset.md).
3. In the **Inspector** window, go to **Rendering** > **Dynamic resolution**.
4. Enable **Enable**.
5. To use framework upscalers on devices that don't support hardware dynamic resolution, set **Dynamic Resolution Type** to **Software**, or enable **Force Screen Percentage**. Devices that use DirectX 11, OpenGL or WebGPU don't support hardware dynamic resolution.
6. Select a [camera](hdrp-camera-component-reference.md) that uses the upscaler.
7. In the **Inspector** window, go to **Rendering**.
8. Enable **HDRP Dynamic Resolution**.
9. Repeat steps 6 to 8 for each camera that uses the upscaler.

## Add a framework upscaler

HDRP uses the first upscaler it can run from the **Advanced Upscalers by Priority** list of the HDRP asset.

To add a framework upscaler to the list:

1. Select your HDRP asset.
2. In the **Inspector** window, go to **Rendering** > **Dynamic resolution**.
3. Under **Advanced Upscalers by Priority**, select **Add** (**+**).
4. Select the upscaler.
5. Drag the upscaler in the list to set its priority. HDRP tries the upscalers from top to bottom.

To use STP, DLSS or FSR2, add the built-in HDRP versions from the same list. The built-in versions replace the framework versions of these upscalers in HDRP. For more information, refer to [HDRP asset](HDRP-Asset.md#DynamicResolution).

Add only upscalers that your target hardware supports. HDRP uses the first framework upscaler in the list without checking whether the device can run it.

If a listed framework upscaler isn't available at runtime, for example because its package isn't installed, HDRP logs a warning and uses the next upscaler in the list.

## Set where the upscaler runs

HDRP runs a framework upscaler at the injection point you set in the HDRP asset.

To set the injection point:

1. Select your HDRP asset.
2. In the **Inspector** window, go to **Rendering** > **Dynamic resolution**.
3. Under the name of the upscaler, set **Injection Point** to one of the following options:
    - **Before Post**: HDRP upscales before post-processing, so post-processing effects run at full resolution. This is the default.
    - **After Depth Of Field**: HDRP upscales after depth of field, so depth of field runs at low resolution and other post-processing effects run at full resolution.
    - **After Post**: HDRP upscales at the end of the pipeline, so post-processing effects run at low resolution.

Select an injection point that the upscaler supports. Temporal and spatial upscalers have different requirements, so the supported injection points depend on the upscaler. For more information, refer to the upscaler documentation.

HDRP then runs the upscaler at that injection point for every camera that uses it. For more information, refer to [Injection points dropdown](HDRP-Asset.md#injection-points).

## Control the render resolution

The **Resolution Mode** property of the upscaler sets how HDRP calculates the render resolution. **Resolution Mode** is available only if the upscaler has quality modes.

To set the resolution mode:

1. Select your HDRP asset.
2. In the **Inspector** window, go to **Rendering** > **Dynamic resolution**.
3. Under the name of the upscaler, set **Resolution Mode** to one of the following options:
    - **Quality Mode**: HDRP renders at the resolution of the upscaler quality mode. HDRP forces the screen percentage to that resolution and ignores the **Minimum Screen Percentage** and **Maximum Screen Percentage** of the HDRP asset.
    - **Custom Scaling**: Dynamic resolution controls the render resolution, within the limits of the upscaler.

The **Inspector** window then displays a message under the upscaler that explains how the resolution mode affects the render resolution.

If you use **Custom Scaling**, the render resolution depends on the limits the upscaler reports:

- If the upscaler supports a range of resolutions, HDRP replaces **Minimum Screen Percentage** and **Maximum Screen Percentage** with the minimum and maximum of that range. If you enable **Force Screen Percentage**, HDRP clamps the forced screen percentage to the same range.
- If the upscaler supports only one resolution for the selected quality mode, HDRP renders at that resolution.
- If the upscaler has no limits, dynamic resolution controls the render resolution freely.

## Change the upscaler at runtime

HDRP reads framework upscaler options only from the HDRP asset.

To change the upscaler at runtime, switch to a quality level that uses a different HDRP asset:

1. Create one HDRP asset for each upscaler setup you want, for example one asset that lists a different upscaler first.
2. Assign each HDRP asset to a separate quality level. For more information, refer to [Quality settings](https://docs.unity3d.com/Manual/class-QualitySettings.html).
3. In a script, call `QualitySettings.SetQualityLevel` to switch to the quality level that uses the HDRP asset you want.

The following example switches to a quality level and makes sure the main camera allows dynamic resolution:

```c#
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

public class UpscalerSwitcher : MonoBehaviour
{
    // Each quality level uses an HDRP asset that lists a different upscaler first.
    public void SetUpscalerQualityLevel(int qualityLevel)
    {
        Camera.main.GetComponent<HDAdditionalCameraData>().allowDynamicResolution = true;
        QualitySettings.SetQualityLevel(qualityLevel, true);
    }
}
```

When the quality level changes, HDRP uses the upscalers and options from the HDRP asset of the new quality level.

## Additional resources

- [Deep learning super sampling (DLSS)](deep-learning-super-sampling-in-hdrp.md)
- [Dynamic resolution](Dynamic-Resolution.md)
- [HDRP asset](HDRP-Asset.md#DynamicResolution)
- [Spatial-Temporal Post-processing](stp/stp-upscaler.md)
- [Upscaler framework](https://docs.unity3d.com/Packages/com.unity.render-pipelines.core@latest?subfolder=/manual/upscaler-framework.html)
