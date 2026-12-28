namespace DocCodeSamples.Tests
{
    using UnityEngine.InputSystem;

    internal class EventMerging
    {
        void DisableMerging()
        {
            #region disableMerging
            InputSystem.settings.disableRedundantEventsMerging = true;
            #endregion
        }
    }
}
