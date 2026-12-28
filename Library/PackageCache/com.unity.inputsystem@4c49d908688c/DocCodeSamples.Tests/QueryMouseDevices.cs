namespace DocCodeSamples.Tests
{
    using UnityEngine;
    using UnityEngine.InputSystem;

    internal class QueryMouseDevices
    {
        void GetCurrentMouse()
        {
            #region currentMouse
            var mouse = Mouse.current;
            #endregion
        }

        void WarpCursor()
        {
            #region warpCursor
            Mouse.current.WarpCursorPosition(new Vector2(123, 234));
            #endregion
        }
    }
}
