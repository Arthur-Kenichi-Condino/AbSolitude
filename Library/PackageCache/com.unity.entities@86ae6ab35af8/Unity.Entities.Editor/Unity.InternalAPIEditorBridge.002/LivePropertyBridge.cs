using System;
using UnityEditor;
using UnityObject = UnityEngine.Object;

namespace Unity.Editor.Bridge
{
    static class LivePropertyBridge
    {
        // The InspectorUtility.LiveProperty*Callback delegate types are used but internal to UnityEditor.
        public static void EnableLivePropertyFeatureGlobally(bool enableLivePropertyFeatureGlobally) => SerializedObject.EnableLivePropertyFeatureGlobally(enableLivePropertyFeatureGlobally);
        public static void AddLivePropertyOverride(Type type, Action<SerializedObject, bool> callback) => InspectorUtility.SetLivePropertyOverride(type, callback.Invoke);
        public static void AddLivePropertyChanged(Type type, Func<UnityObject[], bool> callback) => InspectorUtility.SetLivePropertyChanged(type, callback.Invoke);
    }
}
