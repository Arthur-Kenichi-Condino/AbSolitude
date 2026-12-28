namespace DocCodeSamples.Tests
{
    using UnityEngine;
    using UnityEngine.InputSystem.EnhancedTouch;

    internal class SimulateTouchInputExample : MonoBehaviour
    {
        #region enableTouchSimulation
        void OnEnable()
        {
            TouchSimulation.Enable();
        }
        #endregion
    }
}
