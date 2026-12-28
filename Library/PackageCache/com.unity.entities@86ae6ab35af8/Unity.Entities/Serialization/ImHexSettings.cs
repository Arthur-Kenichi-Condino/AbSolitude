#if UNITY_EDITOR
namespace Unity.Entities
{
    /// <summary>
    /// Convenience accessor for ImHex pattern generation setting.
    /// </summary>
    internal static class ImHexSettings
    {
        // EntitiesDebuggingSettings in Unity.Scenes.Editor writes its GenerateImHexPatterns value here as it loads and changes.
        static bool s_Enabled;

        /// <summary>
        /// When true, ImHex pattern files (.hexpat) are generated during Entities serialization.
        /// </summary>
        public static bool Enabled
        {
            get => s_Enabled;
            set => s_Enabled = value;
        }
    }
}
#endif
