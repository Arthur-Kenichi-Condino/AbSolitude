namespace DocCodeSamples.Tests
{
    internal class EnableCorrectInputSystem
    {
        void CheckEnabledBackends()
        {
            #region scriptingSymbols
#if ENABLE_INPUT_SYSTEM
            // New input system backends are enabled.
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            // Old input backends are enabled.
#endif
            #endregion
        }
    }
}
