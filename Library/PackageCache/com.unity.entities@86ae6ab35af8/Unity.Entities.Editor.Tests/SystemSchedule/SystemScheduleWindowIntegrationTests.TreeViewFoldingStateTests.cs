using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Unity.Entities.Editor.Tests
{
    partial class SystemScheduleWindowIntegrationTests
    {
        List<string> m_ExpandedNodeNamesToTest =
            new List<string> {
                "Live Conversion Editor System Group",
                "Scene System Group",
                "Simulation System Group",
                "System Schedule Test Group",
                "Presentation System Group"
                };

        [UnityTest]
#if ENABLE_CORECLR
        [Explicit("CoreCLR: exiting play mode fails the test with 'Errors occurred during domain reload' because UnityEngine.Profiling.Recorder finalizers run after the native ProfilerRecorder list is torn down, so each Dispose raises the debug-only 'Trying to release an already dead profiler recorder' assert. Profiler-area issue, not an Entities one - the MethodAccessException this test used to hit is fixed.")]
#endif
        public IEnumerator SystemScheduleWindow_TreeViewFoldingState_PlayToEditorMode()
        {
            yield return new EnterPlayMode();
            if (EditorSettings.enterPlayModeOptionsEnabled &&
                (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableDomainReload) != 0)
            {
                CreateTestSystems(World.DefaultGameObjectInjectionWorld);
            }

            yield return new SystemScheduleTestUtilities.UpdateSystemGraph(typeof(SystemScheduleTestGroup));
            var systemTreeViewPlayMode = m_SystemScheduleWindow.rootVisualElement.Q<SystemTreeView>();
            foreach(var item in systemTreeViewPlayMode.TreeViewRootItems)
            {
                SystemScheduleTestUtilities.ExpandAllGroupNodes(systemTreeViewPlayMode, item.data);
            }

            // Editor mode
            yield return new ExitPlayMode();
            CreateTestSystems(World.DefaultGameObjectInjectionWorld);

            yield return new SystemScheduleTestUtilities.UpdateSystemGraph(typeof(SystemScheduleTestGroup));

            var systemTreeViewEditorMode = m_SystemScheduleWindow.rootVisualElement.Q<SystemTreeView>();
            var resultList = new List<string>();
            foreach(var item in systemTreeViewPlayMode.TreeViewRootItems)
            {
                SystemScheduleTestUtilities.CollectExpandedGroupNodeNames(systemTreeViewEditorMode, item.data, resultList);
            }
            Assert.That(resultList.Count, Is.GreaterThanOrEqualTo(m_ExpandedNodeNamesToTest.Count));
            Assert.That(m_ExpandedNodeNamesToTest, Is.SubsetOf(resultList));
        }

        [UnityTest]
        public IEnumerator SystemScheduleWindow_TreeViewFoldingState_EditorToPlayMode()
        {
            // Editor mode
            yield return new SystemScheduleTestUtilities.UpdateSystemGraph(typeof(SystemScheduleTestGroup));
            var systemTreeViewEditorMode = m_SystemScheduleWindow.rootVisualElement.Q<SystemTreeView>();
            foreach(var item in systemTreeViewEditorMode.TreeViewRootItems)
            {
                SystemScheduleTestUtilities.ExpandAllGroupNodes(systemTreeViewEditorMode, item.data);
            }

            // Play mode
            yield return new EnterPlayMode();
            if (EditorSettings.enterPlayModeOptionsEnabled &&
                (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableDomainReload) != 0)
            {
                CreateTestSystems(World.DefaultGameObjectInjectionWorld);
            }

            yield return new SystemScheduleTestUtilities.UpdateSystemGraph(typeof(SystemScheduleTestGroup));

            var systemTreeViewPlayMode = m_SystemScheduleWindow.rootVisualElement.Q<SystemTreeView>();
            var resultList = new List<string>();

            foreach(var item in systemTreeViewPlayMode.TreeViewRootItems)
            {
                SystemScheduleTestUtilities.CollectExpandedGroupNodeNames(systemTreeViewPlayMode, item.data, resultList);
            }

            Assert.That(resultList.Count, Is.GreaterThanOrEqualTo(m_ExpandedNodeNamesToTest.Count));
            Assert.That(m_ExpandedNodeNamesToTest, Is.SubsetOf(resultList));

            yield return new ExitPlayMode();
        }
    }
}
