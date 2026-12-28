namespace DocCodeSamples.Tests
{
    using UnityEngine.InputSystem;

    internal class RestoreOriginalBindings
    {
        void RemoveOverrides(PlayerInput playerInput)
        {
            #region removeBindingOverrides
            // Remove binding overrides from the first binding of the "fire" action.
            playerInput.actions["fire"].RemoveBindingOverride(0);

            // Remove all binding overrides from the "fire" action.
            playerInput.actions["fire"].RemoveAllBindingOverrides();

            // Remove all binding overrides from a player's actions.
            playerInput.actions.RemoveAllBindingOverrides();
            #endregion
        }
    }
}
