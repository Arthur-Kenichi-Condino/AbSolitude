using JetBrains.Annotations;
using Unity.Entities.UI;
using UnityEditor;
using UnityEngine.Pool;
using UnityEngine.UIElements;

namespace Unity.Entities.Editor
{
    class SystemDependenciesTab : ITabContent
    {
        public string TabName { get; } = L10n.Tr("Dependencies", null);
        public SystemProxy SystemProxy { get; }

        public SystemDependenciesTab(SystemProxy systemProxy) => SystemProxy = systemProxy;

        public void OnTabVisibilityChanged(bool isVisible) {}
    }

    [UsedImplicitly]
    class SystemDependenciesInspector : PropertyInspector<SystemDependenciesTab>
    {
        VisualElement m_SectionContainer;

        public override VisualElement Build()
        {
            var root = new VisualElement();
            Resources.Templates.DotsEditorCommon.AddStyles(root);
            m_SectionContainer = new VisualElement();
            root.Add(m_SectionContainer);

            m_SectionContainer.Add(BuildDependencyView());

            Update();
            return root;
        }

        VisualElement BuildDependencyView()
        {
            using var _ = ListPool<ComponentViewData>.Get(out var readList);
            using var __ = ListPool<ComponentViewData>.Get(out var writeList);
            Target.SystemProxy.FillListWithJobDependencyForReadingSystems(readList);
            Target.SystemProxy.FillListWithJobDependencyForWritingSystems(writeList);

            var sectionElement = new VisualElement();

            var readSection = new FoldoutWithoutActionButton
            {
                HeaderName = { text = L10n.Tr("Read Dependencies", null) },
                MatchingCount = { text = readList.Count.ToString() }
            };
            readSection.Q<Toggle>().AddToClassList(UssClasses.FoldoutWithoutActionButton.ToggleNoBorder);
            sectionElement.Add(readSection);

            var writeSection = new FoldoutWithoutActionButton
            {
                HeaderName = { text = L10n.Tr("Write Dependencies", null) },
                MatchingCount = { text = writeList.Count.ToString() }
            };
            writeSection.Q<Toggle>().AddToClassList(UssClasses.FoldoutWithoutActionButton.ToggleNoBorder);
            sectionElement.Add(writeSection);

            foreach (var comp in readList)
                readSection.Add(new ComponentView(comp));

            foreach (var comp in writeList)
                writeSection.Add(new ComponentView(comp));

            return sectionElement;
        }
    }
}
