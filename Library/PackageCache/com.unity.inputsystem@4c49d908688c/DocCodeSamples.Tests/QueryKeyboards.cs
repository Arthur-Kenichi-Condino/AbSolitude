namespace DocCodeSamples.Tests
{
    using UnityEngine.InputSystem;

    internal class QueryKeyboards
    {
        void FindKeyByCharacter()
        {
            #region findKeyOnLayout
            // Find key that generates a 'q' character according to the current keyboard layout.
            var qKey = Keyboard.current.FindKeyOnCurrentKeyboardLayout("q");
            #endregion
        }

        void DetectAndroidBackButton()
        {
            #region androidBackButton
            // On Android, the Input System reports the back button as the Escape key.
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                // Respond to the back button. For example, open a pause menu.
            }
            #endregion
        }
    }
}
