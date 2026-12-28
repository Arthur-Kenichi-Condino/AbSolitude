using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace UnityEditor.TestTools.TestRunner.UnityTestProtocol
{
    [InitializeOnLoad]
    internal static class UnityTestProtocolStarter
    {
        static UnityTestProtocolStarter()
        {
            var commandLineArgs = Environment.GetCommandLineArgs();
            //Ensuring that it is used only when tests are run using UTR.
            if (IsEnabled())
            {
                var api = ScriptableObject.CreateInstance<TestRunnerApi>();
                var listener = new UnityTestProtocolListener(GetRepositoryPath(commandLineArgs));
                api.RegisterCallbacks(listener);
            }
        }

        // Command line can't change mid-process, so cache it. This is checked per span.
        private static readonly Lazy<bool> s_IsEnabled = new Lazy<bool>(() =>
        {
            var commandLineArgs = Environment.GetCommandLineArgs();
            return commandLineArgs.Contains("-automated") && commandLineArgs.Contains("-runTests");
        });

        internal static bool IsEnabled() => s_IsEnabled.Value;

        private static string GetRepositoryPath(IReadOnlyList<string> commandLineArgs)
        {
            for (var i = 0; i < commandLineArgs.Count; i++)
            {
                if (commandLineArgs[i].Equals("-projectRepositoryPath"))
                {
                    return commandLineArgs[i + 1];
                }
            }
            return string.Empty;
        }
    }
}
