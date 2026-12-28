using System;
using System.Collections.Generic;

namespace UnityEngine.TestRunner.NUnitExtensions.Runner
{
    internal class UnityWorkItemDataHolder
    {
        public static List<string> alreadyStartedTests = new List<string>();
        public static List<string> alreadyExecutedTests;

        // Start times of the tests in alreadyStartedTests, i.e. the ones that were still running when
        // the last domain reload happened. Their rebuilt work items get a resume-time Context.StartTime,
        // so this is the only record left of when they actually began.
        public static Dictionary<string, DateTime> alreadyStartedTestStartTimes;

#if UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticsOnLoad()
        {
            alreadyStartedTests = new List<string>();
            alreadyExecutedTests = null;
            alreadyStartedTestStartTimes = null;
        }
#endif
    }
}
