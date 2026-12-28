using System;
using System.Globalization;
using Unity.PerformanceTesting.Data;
using Unity.PerformanceTesting.Runtime;
using UnityEngine;
#if USE_CUSTOM_METADATA
using com.unity.test.metadatamanager;
#endif

namespace Unity.PerformanceTesting
{
    /// <summary>
    /// Helper class to retrieve metadata information about player settings and hardware.
    /// </summary>
    public static class Metadata
    {
        /// <summary>
        /// Gets hardware information.
        /// </summary>
        /// <returns>Hardware information.</returns>
        public static Hardware GetHardware()
        {
            return new Hardware
            {
                OperatingSystem = SystemInfo.operatingSystem,
                DeviceModel = SystemInfo.deviceModel,
                DeviceName = SystemInfo.deviceName,
                ProcessorType = SystemInfo.processorType,
                ProcessorCount = SystemInfo.processorCount,
                GraphicsDeviceName = SystemInfo.graphicsDeviceName,
                SystemMemorySizeMB = SystemInfo.systemMemorySize
            };
        }

        /// <summary>
        /// Sets player settings.
        /// </summary>
        /// <param name="run">Run used to set settings.</param>
        public static void SetPlayerSettings(Run run)
        {
            run.Player.Vsync = QualitySettings.vSyncCount;
            run.Player.AntiAliasing = QualitySettings.antiAliasing;
            run.Player.ColorSpace = QualitySettings.activeColorSpace.ToString();
            run.Player.AnisotropicFiltering = QualitySettings.anisotropicFiltering.ToString();
            run.Player.BlendWeights = QualitySettings.skinWeights.ToString();
            #if UNITY_2022_2_OR_NEWER
            run.Player.ScreenRefreshRate = (int)Math.Round(Screen.currentResolution.refreshRateRatio.value); // casting to int and rounding to ensure backwards compatibility with older package versions
            #else
            run.Player.ScreenRefreshRate = Screen.currentResolution.refreshRate;
            #endif
            run.Player.ScreenWidth = Screen.currentResolution.width;
            run.Player.ScreenHeight = Screen.currentResolution.height;
            run.Player.Fullscreen = Screen.fullScreen;
            run.Player.Batchmode = Application.isBatchMode;
            run.Player.Development = Application.isEditor || Debug.isDebugBuild;
            run.Player.Platform = Application.platform.ToString();
            run.Player.GraphicsApi = SystemInfo.graphicsDeviceType.ToString();
            run.Player.RenderThreadingMode = SystemInfo.renderingThreadingMode.ToString();
            run.Player.MtRendering = SystemInfo.graphicsMultiThreaded;
            run.Player.GraphicsJobs = SystemInfo.renderingThreadingMode.ToString().IndexOf("Job", StringComparison.InvariantCultureIgnoreCase) >= 0;
            run.Player.UnityGraphicsKernel = IsUnityGraphicsKernel();

            // ScriptingBackend was filled in from PlayerSettings when the run was created. If we
            // are running EditMode or PlayMode performance tests from within the editor, we should
            // not use the ScriptingBackend for a player which is never built, but instead report
            // the scripting backend of the Editor, so that results from a CoreCLR editor are not
            // conflated with results from a Mono editor.
            // Tests run from standalone players should use the original ScriptingBackend from
            // PlayerSettings.
            if (Application.isEditor)
            {
#if ENABLE_CORECLR
                run.Player.ScriptingBackend = "CoreCLR";
#else
                run.Player.ScriptingBackend = "Mono2x";
#endif
            }
        }

        // There isn't currently a proper runtime API for this, so UGK is detected through two signals:
        // - GfxDeviceUGK appends " (UGK)" to the graphics device version. This also covers UGK selected in
        //   Player Settings and platforms (e.g. iOS) where the player arguments are not in the managed command line.
        // - -force-ugk on the command line, kept because some platforms (Switch/Switch2) may overwrite the version string.
        static bool IsUnityGraphicsKernel()
        {
            try
            {
                if (SystemInfo.graphicsDeviceVersion.EndsWith("(UGK)", StringComparison.Ordinal))
                    return true;
            }
            catch (NotSupportedException)
            {
                // Fall through to the command line check.
            }

            try
            {
                return Array.Exists(Environment.GetCommandLineArgs(), arg => arg.Equals("-force-ugk", StringComparison.OrdinalIgnoreCase));
            }
            catch (NotSupportedException)
            {
                // In some environments (WebGL) we can't query command line arguments, so we leave the default of false.
                return false;
            }
        }

        /// <summary>
        /// Loads run from resources.
        /// </summary>
        /// <returns>Performance run data loaded from resources.</returns>
        public static Run GetFromResources()
        {
            var run = ResourcesLoader.Load<Run>(Utils.TestRunInfo, Utils.PlayerPrefKeyRunJSON);
            SetRuntimeSettings(run);

            return run;
        }

        /// <summary>
        /// Sets runtime player settings on a run.
        /// </summary>
        /// <param name="run">Run used to set settings.</param>
        public static void SetRuntimeSettings(Run run)
        {
            run.Hardware = GetHardware();
            SetPlayerSettings(run);
            run.TestSuite = Application.isPlaying ? "Playmode" : "Editmode";
#if USE_CUSTOM_METADATA
            SetCustomMetadata(run);
#endif
        }

#if USE_CUSTOM_METADATA
        private static void SetCustomMetadata(Run run)
        {
            var customMetadataManager = new CustomMetadataManager(run.Dependencies);
            // This field is historically not used so we can safely store additional string delimited
            // metadata here, then parse the metadata values out on the SQL side to give us access
            // to additional metadata that would normally require a schema change, or a property back field
            run.Player.AndroidTargetSdkVersion = customMetadataManager.GetCustomMetadata();
        }
#endif
    }
}