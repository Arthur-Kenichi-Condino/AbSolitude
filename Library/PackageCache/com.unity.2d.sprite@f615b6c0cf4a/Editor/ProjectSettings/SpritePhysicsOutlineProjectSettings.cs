using System.Collections.Generic;

using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace UnityEditor.U2D.Sprites.ProjectSettings
{
    // Registers the "2D/Physics Outline" page in Project Settings, hosting the sprite physics-outline algorithm options.
    // It sits under its own "Physics Outline" node rather than a shared "2D/Sprite" page, leaving "2D/Sprite" free for future 2D team use.
    internal static class SpritePhysicsOutlineProjectSettings
    {
        /// <summary>
        /// Builds the Project Settings page for the sprite physics-outline options, shown under "2D/Physics Outline".
        /// </summary>
        [SettingsProvider]
        public static SettingsProvider CreateSettingsProvider()
        {
            var keywords = new HashSet<string> { "physics", "outline", "algorithm", "collider", "legacy" };

            var provider = new SettingsProvider("Project/2D/Physics Outline", SettingsScope.Project, keywords)
            {
                activateHandler = (_, root) =>
                {
                    var styleSheet = EditorGUIUtility.Load("UIPackageResources/Settings/UIToolkitSettingsView.uss") as StyleSheet;

                    var scrollView = new ScrollView(ScrollViewMode.Vertical);
                    if (styleSheet != null)
                        scrollView.styleSheets.Add(styleSheet);

                    scrollView.style.flexGrow = 1;
                    root.Add(scrollView);

                    var container = new VisualElement();
                    container.AddToClassList("uitoolkit-settings-container");

                    // Mark the container as an inspector element so UI Toolkit's aligned fields share one label column.
                    // BaseField.AlignLabel skips alignment unless it finds an ancestor carrying this class.
                    container.AddToClassList(InspectorElement.ussClassName);
                    container.style.marginRight = container.style.marginLeft;
                    scrollView.Add(container);

                    var header = new Label(L10n.Tr("Physics Outline", null));
                    header.AddToClassList("uitoolkit-settings-header");
                    container.Add(header);

                    var toggle = new Toggle(L10n.Tr("Use Legacy Algorithm", null))
                    {
                        tooltip = L10n.Tr("Generate physics outlines with the legacy algorithm instead of the improved sub-pixel algorithm.", null),
                        value = SpritePhysicsOutlineSettings.instance.useLegacyAlgorithm
                    };
                    toggle.RegisterValueChangedCallback(evt => SpritePhysicsOutlineSettings.instance.useLegacyAlgorithm = evt.newValue);
                    toggle.AddToClassList(Toggle.alignedFieldUssClassName);
                    container.Add(toggle);
                }
            };

            return provider;
        }
    }
}
