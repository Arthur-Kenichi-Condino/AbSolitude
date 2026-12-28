namespace DocCodeSamples.Tests
{
    using UnityEngine;
    using UnityEngine.InputSystem;

    internal class SetCallbacksOnActions
    {
        InputAction jumpAction;
        InputActionMap playerActionMap;

        void SetActionCallbacks()
        {
            #region actionCallbacks
            jumpAction = InputSystem.actions.FindAction("Jump");

            jumpAction.started += context => { /* Action was started */ };
            jumpAction.performed += context => { /* Action was performed */ };
            jumpAction.canceled += context => { /* Action was canceled */ };
            #endregion
        }

        void SetActionMapCallback()
        {
            #region actionMapCallback
            playerActionMap = InputSystem.actions.FindActionMap("Player");

            playerActionMap.actionTriggered +=
                context => { /* An action in the map was started, performed, or canceled */ };
            #endregion
        }

        void SetGlobalCallback()
        {
            #region globalCallback
            InputSystem.onActionChange +=
                (obj, change) =>
                {
                    // obj can be either an InputAction or an InputActionMap
                    // depending on the specific change.
                    switch (change)
                    {
                        case InputActionChange.ActionStarted:
                        case InputActionChange.ActionPerformed:
                        case InputActionChange.ActionCanceled:
                            Debug.Log($"{((InputAction)obj).name} {change}");
                            break;
                    }
                };
            #endregion
        }
    }
}
