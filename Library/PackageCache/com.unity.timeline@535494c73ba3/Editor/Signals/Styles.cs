using UnityEngine;

namespace UnityEditor.Timeline.Signals
{
    static class Styles
    {
        public static readonly GUIContent RetroactiveLabel = TimelineL10n.TextContent("Retroactive", "Use retroactive to emit this signal even if playback starts afterwards.");
        public static readonly GUIContent EmitOnceLabel = TimelineL10n.TextContent("Emit Once", "Emit the signal once during loops.");
        public static readonly GUIContent EmitSignalLabel = TimelineL10n.TextContent("Emit Signal", "Select which Signal Asset to emit.");
        public static readonly GUIContent ObjectLabel = TimelineL10n.TextContent("Receiver Component on", "The Signal Receiver Component on the bound GameObject.");

        public static readonly GUIContent CreateNewSignal = TimelineL10n.TextContent("Create Signal...");
        public static readonly GUIContent AddSignalReceiverComponent = TimelineL10n.TextContent("Add Signal Receiver", "Creates a Signal Receiver component on the track binding and the reaction for the current signal.");
        public static readonly GUIContent EmptySignalList = TimelineL10n.TextContent("None");
        public static readonly GUIContent AddReactionButton = TimelineL10n.TextContent("Add Reaction");

        public static readonly GUIContent NewSignalWindowTitle = TimelineL10n.TextContent("Create Signal Key");
        public static readonly GUIContent NewSignalDefaultName = TimelineL10n.TextContent("New Signal");
        public static readonly GUIContent NewSignalWindowMessage = TimelineL10n.TextContent("Create Signal Key");

        public static readonly string SignalListDuplicateOption = TimelineL10n.Translate("Duplicate");
        public static readonly string SignalListDeleteOption = TimelineL10n.Translate("Delete");
        public static readonly string NoBoundGO = TimelineL10n.Translate("Track has no bound GameObject.");
        public static readonly string MultiEditNotSupportedOnDifferentBindings = TimelineL10n.Translate("Multi-edit not supported for SignalReceivers on tracks bound to different GameObjects.");
        public static readonly string MultiEditNotSupportedOnDifferentSignals = TimelineL10n.Translate("Multi-edit not supported for SignalReceivers when SignalEmitters use different Signals.");

        public static readonly string UndoCreateSignalAsset = TimelineL10n.Translate("Create New Signal Asset");
        public static readonly string UndoDuplicateRow = TimelineL10n.Translate("Duplicate Row");
        public static readonly string UndoDeleteRow = TimelineL10n.Translate("Delete Row");
        public static readonly string UndoAddReaction = TimelineL10n.Translate("Add Signal Receiver Reaction");
        public static readonly string NoReaction = TimelineL10n.Translate("No reaction for {0} has been defined in this receiver");
        public static readonly string NoSignalReceiverComponent = TimelineL10n.Translate("There is no Signal Receiver component on {0}");
        public static readonly string ProjectHasNoSignalAsset = TimelineL10n.Translate("Your project contains no Signal assets");

        //Icons
        public static readonly GUIStyle OptionsStyle = DirectorStyles.GetGUIStyle("Icon.Options");
        public static readonly GUIContent SignalEmitterIcon = EditorGUIUtility.IconContent("SignalEmitter Icon");
    }
}
