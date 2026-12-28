namespace DocCodeSamples.Tests
{
    using UnityEngine.InputSystem;

    internal class GyroscopeBiasAndDrift
    {
        void EnableBiasCorrectedGyroscope()
        {
            #region enableBiasCorrectedGyroscope
            if (BiasCorrectedGyroscope.current != null)
                InputSystem.EnableDevice(BiasCorrectedGyroscope.current);
            #endregion
        }
    }
}
