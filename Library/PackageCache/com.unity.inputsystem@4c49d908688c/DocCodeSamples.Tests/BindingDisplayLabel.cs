#if UNITY_INPUT_SYSTEM_ENABLE_UI
namespace DocCodeSamples.Tests
{
    #region updateDisplay
    using UnityEngine;
    using UnityEngine.InputSystem;
    using UnityEngine.UI;

    public class BindingDisplayLabel : MonoBehaviour
    {
        public InputActionReference actionReference;
        public Text label;

        void OnEnable()
        {
            InputSystem.onActionChange += OnActionChange;
            UpdateDisplay();
        }

        void OnDisable()
        {
            InputSystem.onActionChange -= OnActionChange;
        }

        void OnActionChange(object obj, InputActionChange change)
        {
            // The bound controls change after a rebind, a device change, or a keyboard layout change.
            if (change == InputActionChange.BoundControlsChanged)
                UpdateDisplay();
        }

        void UpdateDisplay()
        {
            label.text = actionReference.action.GetBindingDisplayString();
        }
    }
    #endregion
}
#endif
