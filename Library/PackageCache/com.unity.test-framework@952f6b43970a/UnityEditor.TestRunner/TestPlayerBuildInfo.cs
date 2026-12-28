namespace UnityEditor.TestTools
{
    /// <summary>
    /// Provides information about the current test player build initiated by the Test Runner.
    /// Use in <see cref="UnityEditor.Build.IPreprocessBuildWithReport"/> and
    /// <see cref="UnityEditor.Build.IPostprocessBuildWithReport"/> callbacks.
    /// </summary>
    public static class TestPlayerBuildInfo
    {
        /// <summary>
        /// Returns true during a Test Runner player build when the player is intended to auto-run
        /// after building. This property is the reliable way to check auto-run intent in build
        /// callbacks when the build is initiated by the Test Runner.
        /// </summary>
        public static bool IsAutoRunPlayer => SessionState.GetBool("TestRunner.AutoRunPlayer", false);
    }
}
