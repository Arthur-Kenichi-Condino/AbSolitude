namespace DocCodeSamples.Tests
{
    using UnityEngine;
    using UnityEngine.InputSystem;

    internal class UsingActionsWorkflowReferences : MonoBehaviour
    {
        #region InputActionReference_fields
        // Assign these actions in the Inspector window.
        public InputActionReference moveAction;
        public InputActionReference jumpAction;
        #endregion

        void Update()
        {
            #region InputActionReference_read
            Vector2 moveValue = moveAction.action.ReadValue<Vector2>();
            // Your movement code here.

            if (jumpAction.action.IsPressed())
            {
                // Your jump code here.
            }
            #endregion
        }
    }
}
