using UnityEngine;
using UnityEditor;

[assembly: UnityEditor.Localization]

namespace UnityEditor.Timeline
{
    internal static class TimelineL10n
    {
        // Must match the assembly name, which is what the .po files are registered under.
        const string k_GroupName = "Unity.Timeline.Editor";

        public static string Translate(string str)
        {
            return global::UnityEditor.L10n.Tr(str, k_GroupName);
        }

        public static GUIContent TextContent(string text, string tooltip = null)
        {
            return global::UnityEditor.L10n.TextContent(text, tooltip, null, k_GroupName);
        }

        public static GUIContent TextContentWithIcon(string text, string tooltip, Texture icon)
        {
            return global::UnityEditor.L10n.TextContentWithIcon(text, tooltip, icon, k_GroupName);
        }

        public static GUIContent TextContentWithIcon(string text, string tooltip, string iconName)
        {
            return global::UnityEditor.L10n.TextContentWithIcon(text, tooltip, iconName, k_GroupName);
        }

        public static GUIContent TextContentWithIcon(string text, string tooltip, MessageType messageType)
        {
            return global::UnityEditor.L10n.TextContentWithIcon(text, tooltip, messageType, k_GroupName);
        }

        public static GUIContent IconContent(string iconName, string tooltip)
        {
            return global::UnityEditor.L10n.IconContent(iconName, tooltip, k_GroupName);
        }

        public static GUIContent IconContent(Texture icon, string tooltip)
        {
            return global::UnityEditor.L10n.IconContent(icon, tooltip, k_GroupName);
        }
    }
}
