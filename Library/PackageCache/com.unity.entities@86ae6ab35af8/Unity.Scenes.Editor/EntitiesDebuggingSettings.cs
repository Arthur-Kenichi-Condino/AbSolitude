using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Unity.Entities
{
    /// <summary>
    /// Debug settings for Entities serialization and baking.
    /// </summary>
    [FilePath("UserSettings/EntitiesDebuggingSettings.asset", FilePathAttribute.Location.ProjectFolder)]
    internal class EntitiesDebuggingSettings : ScriptableSingleton<EntitiesDebuggingSettings>
    {
        [SerializeField]
        bool m_GenerateImHexPatterns;

        [InitializeOnLoadMethod]
        static void Load() => _ = instance;

        // Serialization code reads the value from ImHexSettings; loading and ReloadFromDisk both pass through here.
        void OnEnable() => ImHexSettings.Enabled = m_GenerateImHexPatterns;

        /// <summary>
        /// When true, ImHex pattern files (.hexpat) are generated during Entities serialization.
        /// </summary>
        public static bool GenerateImHexPatterns
        {
            get => instance.m_GenerateImHexPatterns;
            set
            {
                if (instance.m_GenerateImHexPatterns == value)
                    return;
                instance.m_GenerateImHexPatterns = value;
                ImHexSettings.Enabled = value;
                instance.Save();
            }
        }

        void Save()
        {
            if (AssetDatabase.IsAssetImportWorkerProcess())
                return;
            Save(true);
        }

        /// <summary>
        /// Reloads settings from disk. Call this in worker processes before reading settings.
        /// </summary>
        internal static void ReloadFromDisk()
        {
            var singletonType = typeof(ScriptableSingleton<EntitiesDebuggingSettings>);
            var instanceField = singletonType.GetField("s_Instance", BindingFlags.Static | BindingFlags.NonPublic);

            // Destroy existing instance if any
            if (instanceField?.GetValue(null) != null)
            {
                Object.DestroyImmediate(instance);
                instanceField.SetValue(null, null);
            }

            // Force reload from disk by calling CreateAndLoad
            var createAndLoad = singletonType.GetMethod("CreateAndLoad", BindingFlags.Static | BindingFlags.NonPublic);
            createAndLoad?.Invoke(null, null);
        }
    }
}
