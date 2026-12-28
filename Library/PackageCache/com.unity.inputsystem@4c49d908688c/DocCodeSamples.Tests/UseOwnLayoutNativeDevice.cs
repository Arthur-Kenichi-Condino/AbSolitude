namespace DocCodeSamples.Tests
{
    #region registerLayout
    using UnityEngine;
    using UnityEngine.InputSystem;
    #if UNITY_EDITOR
    using UnityEditor;
    #endif

    // InitializeOnLoad runs the static constructor after each domain reload in the Unity Editor.
    #if UNITY_EDITOR
    [InitializeOnLoad]
    #endif
    public class MyControllerLayout
    {
        // Replace Gamepad with the name in the Layout field of the device window.
        const string k_LayoutJson = @"
        {
            ""name"": ""MyController"",
            ""extend"": ""Gamepad"",
            ""device"": {
                ""product"": ""MyController"",
                ""manufacturer"": ""MyCompany""
            }
        }";

        static MyControllerLayout()
        {
            InputSystem.RegisterLayout(k_LayoutJson);
        }

        // In builds, calling this empty method at startup runs the static constructor.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void InitializeInPlayer() {}
    }
    #endregion
}
