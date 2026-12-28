namespace DocCodeSamples.Tests
{
    using UnityEngine;
    using UnityEngine.InputSystem;

    internal class SaveLoadRebinds
    {
        void SaveAndLoad(PlayerInput playerInput)
        {
            #region saveLoadRebinds
            // Store player rebinds in PlayerPrefs.
            var rebinds = playerInput.actions.SaveBindingOverridesAsJson();
            PlayerPrefs.SetString("rebinds", rebinds);

            // Restore player rebinds from PlayerPrefs (removes all existing
            // overrides on the actions; pass `false` for second argument
            // in case you want to prevent that).
            var savedRebinds = PlayerPrefs.GetString("rebinds");
            playerInput.actions.LoadBindingOverridesFromJson(savedRebinds);
            #endregion
        }
    }
}
