using System;
using System.Globalization;

using UnityEngine;
using UnityEngine.UIElements;

namespace UnityEditor.U2D.Sprites.SpriteEditorTool
{
    // The tool overlay panel for the Custom Physics Outline module.
    // It mirrors the standard outline panel but replaces the generate button plus force toggle with a single scope dropdown, and keeps its own compact, aligned layout.
    [UxmlElement]
    internal partial class SpritePhysicsOutlineToolOverlayPanel : VisualElement, ISpriteOutlineToolPanel
    {
        // Which sprites a Generate action applies to.
        internal enum GenerateScope
        {
            [InspectorName("Selected")]
            Selected,

            [InspectorName("All (skip existing)")]
            AllSkipExisting,

            [InspectorName("All (overwrite)")]
            AllOverwrite
        }

        // Which sprites a Reset action applies to.
        // Only two scopes exist because the underlying operation (replace with the sprite's Custom Outline shape) has no "skip existing" concept to expose.
        internal enum ResetScope
        {
            [InspectorName("Selected")]
            Selected,

            [InspectorName("All (overwrite)")]
            AllOverwrite
        }

        // EditorPrefs keys that persist the chosen scopes across sessions.
        const string kGenerateScopeKey = "UnityEditor.U2D.Sprites/SpritePhysicsOutlineModule/GenerateScope";
        const string kResetScopeKey = "UnityEditor.U2D.Sprites/SpritePhysicsOutlineModule/ResetScope";

        // EditorPrefs key that persists the Snap toggle for this module across sessions and panel rebuilds.
        // This key is distinct from the standard Custom Outline module's Snap key so each module keeps its own preference.
        const string kSnapKey = "UnityEditor.U2D.Sprites/SpritePhysicsOutlineModule/Snap";

        // EditorPrefs key that persists the Detect Holes toggle for this module across sessions and panel rebuilds.
        const string kHoleDetectionKey = "UnityEditor.U2D.Sprites/SpritePhysicsOutlineModule/HoleDetection";

        FloatField m_OutlineDetailField;
        IntegerField m_AlphaToleranceField;
        Slider m_OutlineDetailSlider;
        SliderInt m_AlphaToleranceSlider;
        Toggle m_HoleDetectionToggle;
        Toggle m_SnapToggle;
        Toggle m_OptimizeOutline;
        EnumField m_GenerateScopeField;
        EnumField m_ResetScopeField;
        Button m_GenerateButton;
        Button m_ResetButton;
        Button m_CopyButton;
        Button m_PasteButton;
        bool m_HasSelection;

        // How close, as a fraction of the slider range, a dragged Outline Detail value must come to the detail limit to snap to it.
        private const float kOutlineDetailSnapFraction = 0.02f;

        // The shaded part of the Outline Detail slider that has no further effect, and the detail value it starts at.
        private VisualElement m_OutlineDetailLimitRange;
        private VisualElement m_OutlineDetailDragger;
        private float m_OutlineDetailLimit = 1f;

        public event Action<bool> onGenerateOutline = _ => { };
        public event Action<int> onAlphaToleranceChanged = _ => { };
        public event Action<float> onOutlineDetailChanged = _ => { };
        public event Action onCopy = () => { };
        public event Action onPaste = () => { };
        public event Action onPasteAll = () => { };
        public event Action onPasteAlternate = () => { };
        public event Action onPasteAlternateAll = () => { };

        // The scope the Generate action applies to, chosen in the dropdown and persisted in EditorPrefs.
        public GenerateScope generateScope => (GenerateScope)m_GenerateScopeField.value;

        // The scope the Reset action applies to, chosen in the dropdown and persisted in EditorPrefs.
        public ResetScope resetScope => (ResetScope)m_ResetScopeField.value;

        public bool holeDetection
        {
            get { return m_HoleDetectionToggle.value; }
            set { m_HoleDetectionToggle.SetValueWithoutNotify(value); }
        }

        public bool snapOn
        {
            get { return m_SnapToggle.value; }
            set { m_SnapToggle.SetValueWithoutNotify(value); }
        }

        public float outlineDetail
        {
            get { return m_OutlineDetailField.value; }
            set
            {
                m_OutlineDetailField.SetValueWithoutNotify(value);
                m_OutlineDetailSlider.SetValueWithoutNotify(value);
            }
        }

        public int alphaTolerance
        {
            get { return m_AlphaToleranceField.value; }
            set
            {
                m_AlphaToleranceField.SetValueWithoutNotify(value);
                m_AlphaToleranceSlider.SetValueWithoutNotify(value);
            }
        }

        public bool optimizeOutline
        {
            get => m_OptimizeOutline.value;
            set => m_OptimizeOutline.SetValueWithoutNotify(value);
        }

        public SpritePhysicsOutlineToolOverlayPanel()
        {
            styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>("Packages/com.unity.2d.sprite/Editor/UI/SpriteEditor/SpritePhysicsOutlineToolOverlayPanelStyle.uss"));
            RegisterCallback<MouseDownEvent>((e) => { e.StopPropagation(); });
            RegisterCallback<MouseUpEvent>((e) => { e.StopPropagation(); });
        }

        public void SetPanelMode(bool hasSelection)
        {
            m_HasSelection = hasSelection;

            // Copy and Paste act on the selected sprite only.
            m_CopyButton.SetEnabled(hasSelection);
            m_PasteButton.SetEnabled(hasSelection);

            UpdateGenerateEnabled();
            UpdateResetEnabled();
        }

        // Shades the Outline Detail slider from the limit value to its end, the range where a higher value no longer changes the generated outline.
        // A limit at or above the slider's high value hides the shading.
        public void SetOutlineDetailLimit(float limit)
        {
            m_OutlineDetailLimit = limit;

            var limitText = m_OutlineDetailLimit.ToString("0.00", CultureInfo.InvariantCulture);
            m_OutlineDetailLimitRange.tooltip = string.Format(L10n.Tr("Outline Detail above {0} has no further effect at this sprite's Pixels Per Unit, because physics can't use vertices any closer together.", null), limitText);

            UpdateOutlineDetailLimitLayout();
        }

        // Returns the detail limit when a slider value lands within the snap distance of it, so dragging can stop exactly where the outline stops changing.
        private float SnapToOutlineDetailLimit(float detail)
        {
            if (m_OutlineDetailLimit >= m_OutlineDetailSlider.highValue)
                return detail;

            var snapDistance = kOutlineDetailSnapFraction * (m_OutlineDetailSlider.highValue - m_OutlineDetailSlider.lowValue);
            return Mathf.Abs(detail - m_OutlineDetailLimit) <= snapDistance ? m_OutlineDetailLimit : detail;
        }

        // Starts the shading where the dragger's center sits at the limit value, so it lines up with the value the slider shows.
        private void UpdateOutlineDetailLimitLayout()
        {
            if (m_OutlineDetailLimit >= m_OutlineDetailSlider.highValue)
            {
                m_OutlineDetailLimitRange.style.display = DisplayStyle.None;
                return;
            }

            m_OutlineDetailLimitRange.style.display = DisplayStyle.Flex;

            var trackWidth = m_OutlineDetailLimitRange.parent.layout.width;
            var draggerWidth = m_OutlineDetailDragger.layout.width;
            if (float.IsNaN(trackWidth) || float.IsNaN(draggerWidth))
                return;

            // With no effective range at all, the whole track is shaded rather than starting from the dragger's center at the low value.
            var limitFraction = Mathf.InverseLerp(m_OutlineDetailSlider.lowValue, m_OutlineDetailSlider.highValue, m_OutlineDetailLimit);
            m_OutlineDetailLimitRange.style.left = limitFraction > 0f ? draggerWidth * 0.5f + limitFraction * (trackWidth - draggerWidth) : 0f;
        }

        // Disables Generate only when the chosen scope needs a selection but none exists.
        // The two "All" scopes always apply, so Generate stays available for them regardless of selection.
        void UpdateGenerateEnabled()
        {
            var needsSelection = generateScope == GenerateScope.Selected;
            m_GenerateButton.SetEnabled(!needsSelection || m_HasSelection);
        }

        // Same rule as Generate: Reset-Selected needs a selection, Reset-All (overwrite) always applies.
        void UpdateResetEnabled()
        {
            var needsSelection = resetScope == ResetScope.Selected;
            m_ResetButton.SetEnabled(!needsSelection || m_HasSelection);
        }

        void OnGenerateScopeChanged(ChangeEvent<Enum> evt)
        {
            EditorPrefs.SetInt(kGenerateScopeKey, (int)(GenerateScope)evt.newValue);
            UpdateGenerateEnabled();
        }

        void OnResetScopeChanged(ChangeEvent<Enum> evt)
        {
            EditorPrefs.SetInt(kResetScopeKey, (int)(ResetScope)evt.newValue);
            UpdateResetEnabled();
        }

        void GenerateOutline()
        {
            // The module reads the scope from this panel; the legacy force flag is unused on this path.
            onGenerateOutline(false);
        }

        // Dispatches to the same two module events the old two-button row used, chosen by the scope dropdown instead of by which button was clicked.
        void ResetOutline()
        {
            if (resetScope == ResetScope.Selected)
                onPasteAlternate();
            else
                onPasteAlternateAll();
        }

        void OnCopy() { onCopy(); }
        void OnPaste() { onPaste(); }
        void OnPasteAll() { onPasteAll(); }

        private void BindElements()
        {
            m_GenerateButton = this.Q<Button>("GenerateButton");
            m_GenerateButton.clicked += GenerateOutline;

            m_GenerateScopeField = this.Q<EnumField>("GenerateScopeField");
            var storedScope = (GenerateScope)EditorPrefs.GetInt(kGenerateScopeKey, (int)GenerateScope.Selected);
            m_GenerateScopeField.Init(storedScope);
            m_GenerateScopeField.RegisterValueChangedCallback(OnGenerateScopeChanged);

            m_ResetButton = this.Q<Button>("ResetButton");
            m_ResetButton.clicked += ResetOutline;

            m_ResetScopeField = this.Q<EnumField>("ResetScopeField");
            var storedResetScope = (ResetScope)EditorPrefs.GetInt(kResetScopeKey, (int)ResetScope.Selected);
            m_ResetScopeField.Init(storedResetScope);
            m_ResetScopeField.RegisterValueChangedCallback(OnResetScopeChanged);

            m_CopyButton = this.Q<Button>("CopyButton");
            m_CopyButton.clicked += OnCopy;

            m_PasteButton = this.Q<Button>("PasteButton");
            m_PasteButton.clicked += OnPaste;

            this.Q<Button>("PasteAllButton").clicked += OnPasteAll;

            m_OutlineDetailField = this.Q<FloatField>("OutlineDetailField");
            m_AlphaToleranceField = this.Q<IntegerField>("AlphaToleranceField");

            // The panel is rebuilt from UXML on every Apply, so the Detect Holes toggle is seeded from and saved to EditorPrefs to survive that rebuild instead of resetting to its UXML default.
            m_HoleDetectionToggle = this.Q<Toggle>("HoleDetectionToggle");
            m_HoleDetectionToggle.SetValueWithoutNotify(EditorPrefs.GetBool(kHoleDetectionKey, true));
            m_HoleDetectionToggle.RegisterValueChangedCallback(evt => EditorPrefs.SetBool(kHoleDetectionKey, evt.newValue));

            // The panel is rebuilt from UXML on every Apply, so the Snap toggle is seeded from and saved to EditorPrefs to survive that rebuild instead of resetting to its UXML default.
            m_SnapToggle = this.Q<Toggle>("SnapToggle");
            m_SnapToggle.SetValueWithoutNotify(EditorPrefs.GetBool(kSnapKey, true));
            m_SnapToggle.RegisterValueChangedCallback(evt => EditorPrefs.SetBool(kSnapKey, evt.newValue));

            m_OptimizeOutline = this.Q<Toggle>("OptimizeOutlineToggle");

            m_OutlineDetailSlider = this.Q<Slider>("OutlineDetailSlider");

            // The shading sits in the slider's drag container above the track and below the dragger, so pointer events on it still reach the slider's dragger manipulator.
            var dragContainer = m_OutlineDetailSlider.Q(className: BaseSlider<float>.dragContainerUssClassName);
            var tracker = dragContainer.Q(className: BaseSlider<float>.trackerUssClassName);
            m_OutlineDetailDragger = dragContainer.Q(className: BaseSlider<float>.draggerUssClassName);
            m_OutlineDetailLimitRange = new VisualElement { name = "OutlineDetailLimitRange" };
            m_OutlineDetailLimitRange.AddToClassList("outline-detail-limit-range");
            dragContainer.Insert(dragContainer.IndexOf(tracker) + 1, m_OutlineDetailLimitRange);
            dragContainer.RegisterCallback<GeometryChangedEvent>(_ => UpdateOutlineDetailLimitLayout());
            UpdateOutlineDetailLimitLayout();

            // Slider changes snap to the detail limit, while values typed into the field are used as entered.
            m_OutlineDetailSlider.RegisterValueChangedCallback((evt) =>
            {
                var newValue = SnapToOutlineDetailLimit(evt.newValue);
                if (!newValue.Equals(evt.newValue))
                    m_OutlineDetailSlider.SetValueWithoutNotify(newValue);

                if (!newValue.Equals(m_OutlineDetailField.value))
                {
                    m_OutlineDetailField.SetValueWithoutNotify(newValue);
                    onOutlineDetailChanged(newValue);
                }
            });
            m_OutlineDetailField.RegisterValueChangedCallback((evt) =>
            {
                var newValue = evt.newValue;
                if (!newValue.Equals(m_OutlineDetailSlider.value))
                {
                    newValue = Math.Min(newValue, m_OutlineDetailSlider.highValue);
                    newValue = Math.Max(newValue, m_OutlineDetailSlider.lowValue);
                    m_OutlineDetailSlider.value = newValue;
                    m_OutlineDetailField.SetValueWithoutNotify(newValue);
                    onOutlineDetailChanged(newValue);
                }
            });

            m_AlphaToleranceSlider = this.Q<SliderInt>("AlphaToleranceSlider");
            m_AlphaToleranceSlider.RegisterValueChangedCallback((evt) =>
            {
                if (!evt.newValue.Equals(m_AlphaToleranceField.value))
                {
                    m_AlphaToleranceField.SetValueWithoutNotify(evt.newValue);
                    onAlphaToleranceChanged(evt.newValue);
                }
            });
            m_AlphaToleranceField.RegisterValueChangedCallback((evt) =>
            {
                var newValue = evt.newValue;
                if (!newValue.Equals(m_AlphaToleranceSlider.value))
                {
                    newValue = Math.Min(newValue, m_AlphaToleranceSlider.highValue);
                    newValue = Math.Max(newValue, m_AlphaToleranceSlider.lowValue);
                    m_AlphaToleranceSlider.value = newValue;
                    m_AlphaToleranceField.SetValueWithoutNotify(newValue);
                    onAlphaToleranceChanged(newValue);
                }
            });

            // The panel's user-facing strings live in the UXML as plain text, which does not localize.
            // Set them here through L10n.Tr so the Editor's translation system picks them up.
            this.Q<UnityEngine.UIElements.PopupWindow>("spritePhysicsOutlineTool").text = L10n.Tr("Physics Outline Tool", null);

            m_OutlineDetailSlider.label = L10n.Tr("Outline Detail", null);
            m_OutlineDetailSlider.tooltip = L10n.Tr("Accuracy of the generated outline. Small values will produce simpler outlines. Large values will produce denser outlines that fit to the Sprite better.", null);

            m_AlphaToleranceSlider.label = L10n.Tr("Alpha Tolerance", null);
            m_AlphaToleranceSlider.tooltip = L10n.Tr("Pixels with alpha value smaller than tolerance will be considered transparent during outline detection.", null);

            var holesLabel = this.Q<Label>("DetectHoles");
            holesLabel.text = L10n.Tr("Detect Holes", null);
            holesLabel.tooltip = L10n.Tr("Detect fully-enclosed transparent regions and cut them out as holes in the generated outline.", null);

            var snapLabel = this.Q<Label>("Snap");
            snapLabel.text = L10n.Tr("Snap", null);
            snapLabel.tooltip = L10n.Tr("Snap points to nearest pixel.", null);

            var optimizeLabel = this.Q<Label>("OptimizeOutline");
            optimizeLabel.text = L10n.Tr("Optimize Outline", null);
            optimizeLabel.tooltip = L10n.Tr("Initialize weights automatically for the generated geometry", null);

            m_GenerateButton.text = L10n.Tr("Generate", null);
            m_GenerateButton.tooltip = L10n.Tr("Generate physics outlines for the chosen scope.", null);
            m_GenerateScopeField.tooltip = L10n.Tr("Which sprites the Generate action applies to.", null);

            m_ResetButton.text = L10n.Tr("Reset", null);
            m_ResetButton.tooltip = L10n.Tr("Reset the physics outline to this sprite's Custom Outline shape, for the chosen scope.", null);
            m_ResetScopeField.tooltip = L10n.Tr("Which sprites the Reset action applies to.", null);

            m_CopyButton.text = L10n.Tr("Copy", null);
            m_CopyButton.tooltip = L10n.Tr("Copy outline from Sprite", null);

            m_PasteButton.text = L10n.Tr("Paste", null);
            m_PasteButton.tooltip = L10n.Tr("Paste outline to Sprite", null);

            var pasteAllButton = this.Q<Button>("PasteAllButton");
            pasteAllButton.text = L10n.Tr("Paste All", null);
            pasteAllButton.tooltip = L10n.Tr("Paste outline to all Sprites", null);
        }

        public static SpritePhysicsOutlineToolOverlayPanel GenerateFromUXML()
        {
            var visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Packages/com.unity.2d.sprite/Editor/UI/SpriteEditor/SpritePhysicsOutlineToolOverlayPanel.uxml");
            var clone = visualTree.CloneTree().Q<SpritePhysicsOutlineToolOverlayPanel>("SpritePhysicsOutlineToolOverlayPanel");
            clone.BindElements();
            return clone;
        }
    }
}
