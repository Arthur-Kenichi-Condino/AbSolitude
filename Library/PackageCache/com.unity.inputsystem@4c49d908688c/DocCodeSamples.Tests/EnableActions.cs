namespace DocCodeSamples.Tests
{
    using UnityEngine.InputSystem;

    internal class EnableActions
    {
        void Enable(InputAction lookAction, InputActionMap gameplayActions)
        {
            #region enableActions
            // Enable a single action.
            lookAction.Enable();

            // Enable an entire action map.
            gameplayActions.Enable();
            #endregion
        }

        void SetPriority(InputAction fireAction, InputAction reloadAction)
        {
            #region setPriority
            fireAction.Priority = 10;
            reloadAction.Priority = 5;
            #endregion
        }
    }
}
