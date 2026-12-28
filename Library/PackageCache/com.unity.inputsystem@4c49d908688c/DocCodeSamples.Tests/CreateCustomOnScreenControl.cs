#if UNITY_INPUT_SYSTEM_ENABLE_UI
namespace DocCodeSamples.Tests
{
    #region customOnScreenButton
    using UnityEngine;
    using UnityEngine.EventSystems;
    using UnityEngine.InputSystem.Layouts;
    using UnityEngine.InputSystem.OnScreen;

    // Reports button input when the user presses and releases this UI element.
    [AddComponentMenu("Input/My On-Screen Button")]
    public class MyOnScreenButton : OnScreenControl, IPointerDownHandler, IPointerUpHandler
    {
        // The control that this on-screen button reports input as.
        // The InputControl attribute limits the Control Path picker in the Inspector to buttons.
        [InputControl(layout = "Button")]
        [SerializeField]
        private string m_ControlPath;

        // OnScreenControl reads this property to find the control to send values to.
        protected override string controlPathInternal
        {
            get => m_ControlPath;
            set => m_ControlPath = value;
        }

        // Called when the user presses the UI element.
        public void OnPointerDown(PointerEventData data)
        {
            SendValueToControl(1.0f);
        }

        // Called when the user releases the UI element.
        public void OnPointerUp(PointerEventData data)
        {
            SendValueToControl(0.0f);
        }
    }
    #endregion
}
#endif
