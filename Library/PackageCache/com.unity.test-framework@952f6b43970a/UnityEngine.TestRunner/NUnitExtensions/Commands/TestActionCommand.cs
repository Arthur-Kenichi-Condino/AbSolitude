using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using NUnit.Framework.Internal.Commands;
using UnityEngine.TestRunner.NUnitExtensions.Runner;

namespace UnityEngine.TestTools
{
    internal class TestActionCommand : BeforeAfterTestCommandBase<ITestAction>
    {
        private static readonly Dictionary<MethodInfo, List<ITestAction>> m_TestActionsCache = new Dictionary<MethodInfo, List<ITestAction>>();

        public TestActionCommand(TestCommand innerCommand)
            : base(innerCommand, "BeforeTest", "AfterTest")
        {
            if (Test.TypeInfo?.Type != null)
            {
                BeforeActions = GetTestActionsIncludingAssemblyLevel(Test);
                AfterActions = BeforeActions;
            }
        }

        private ITestAction[] GetTestActionsIncludingAssemblyLevel(ITest test)
        {
            var actions = new List<ITestAction>(GetTestActions(m_TestActionsCache, test));

            var parent = test.Parent;
            while (parent != null)
            {
                if (parent is TestAssembly testAssembly)
                {
                    actions.AddRange(ActionsHelper.GetActionsFromTestAssembly(testAssembly));
                    break;
                }
                parent = parent.Parent;
            }

            return actions.ToArray();
        }

        protected override bool AllowFrameSkipAfterAction(ITestAction action)
        {
            return false;
        }

        protected override IEnumerator InvokeBefore(ITestAction action, Test test, UnityTestExecutionContext context)
        {
            if (!action.Targets.HasFlag(ActionTargets.Test))
            {
                yield break;
            }

            if (test.Fixture == null)
                test.Fixture = context.TestObject;

            action.BeforeTest(test);
            yield return null;
        }

        protected override IEnumerator InvokeAfter(ITestAction action, Test test, UnityTestExecutionContext context)
        {
            if (!action.Targets.HasFlag(ActionTargets.Test))
            {
                yield break;
            }

            action.AfterTest(test);
            yield return null;
        }

        protected override BeforeAfterTestCommandState GetState(UnityTestExecutionContext context)
        {
            // TestActionCommand does not support domain reloads and will not need a persisted state.
            return new BeforeAfterTestCommandState();
        }
    }
}
