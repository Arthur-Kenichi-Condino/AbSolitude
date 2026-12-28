namespace DocCodeSamples.Tests
{
    using UnityEditor;
    using UnityEngine.InputSystem;

    #region penInEditorWindow
    class MyEditorWindow : EditorWindow
    {
        public void OnGUI()
        {
            var pen = Pen.current;
            if (pen != null)
            {
                var position = pen.position.ReadValue();
                var pressure = pen.pressure.ReadValue();

                //...
            }
        }
    }
    #endregion
}
