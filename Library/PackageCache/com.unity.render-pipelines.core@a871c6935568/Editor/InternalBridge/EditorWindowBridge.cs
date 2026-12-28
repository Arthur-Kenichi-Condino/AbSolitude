namespace UnityEditor.Rendering
{
    static class EditorWindowBridge
    {
        public static void RepaintAllInspectors()
            => InspectorWindow.RepaintAllInspectors();
    }
}
