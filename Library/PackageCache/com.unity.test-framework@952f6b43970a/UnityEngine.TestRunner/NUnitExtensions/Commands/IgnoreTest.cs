using System;

namespace UnityEngine.TestTools
{
    // [Serializable] is required so that PlaymodeTestsControllerSettings can carry the ignore list across the play-mode entry boundary via Unity serialization
    [Serializable]
    internal class IgnoreTest
    {
        public string test;
        public string ignoreComment;
    }
}
