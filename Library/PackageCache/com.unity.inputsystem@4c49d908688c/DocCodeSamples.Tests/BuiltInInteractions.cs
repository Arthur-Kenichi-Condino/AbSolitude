namespace DocCodeSamples.Tests
{
    using UnityEngine.InputSystem;

    internal class BuiltInInteractions
    {
        void ShowHoldFeedback(InputAction action)
        {
            #region holdFeedback
            action.started += _ => ShowGunChargeUI();
            action.performed += _ => FinishGunChargingAndHideChargeUI();
            action.canceled += _ => HideChargeUI();
            #endregion
        }

        void ShowGunChargeUI() {}
        void FinishGunChargingAndHideChargeUI() {}
        void HideChargeUI() {}
    }
}
