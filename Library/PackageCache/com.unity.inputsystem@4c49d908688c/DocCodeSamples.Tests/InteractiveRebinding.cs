namespace DocCodeSamples.Tests
{
    #region startRebind
    using UnityEngine;
    using UnityEngine.InputSystem;

    public class InteractiveRebinding : MonoBehaviour
    {
        public InputActionReference actionReference;
        public int bindingIndex;

        InputActionRebindingExtensions.RebindingOperation m_RebindOperation;

        // Assign this method to the On Click event of a UI button.
        public void StartRebind()
        {
            // Cancel any rebind that's still waiting for input.
            m_RebindOperation?.Cancel();

            // The rebinding operation can't start while the action is enabled.
            actionReference.action.Disable();

            m_RebindOperation = actionReference.action
                .PerformInteractiveRebinding(bindingIndex)
                .OnComplete(operation => FinishRebind())
                .OnCancel(operation => FinishRebind())
                .Start();
        }

        void OnDisable()
        {
            // If the UI closes while the rebind waits for input, cancel the rebind,
            // so that later input doesn't rebind the action.
            m_RebindOperation?.Cancel();
        }

        void FinishRebind()
        {
            // Dispose of the operation, so that it doesn't leak memory, and enable the action again.
            m_RebindOperation.Dispose();
            m_RebindOperation = null;
            actionReference.action.Enable();
        }
    }
    #endregion
}
