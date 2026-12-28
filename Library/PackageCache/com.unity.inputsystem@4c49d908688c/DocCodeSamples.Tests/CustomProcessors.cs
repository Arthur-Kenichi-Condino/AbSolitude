using System;
using UnityEngine;
using UnityEditor;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Editor;
using UnityEngine.UIElements;

namespace DocCodeSamples.Tests
{
    #region registernewprocessor
    #if UNITY_EDITOR
    [InitializeOnLoad]
    #endif
    static class MyValueShiftProcessorRegistration
    {
        #if UNITY_EDITOR
        static MyValueShiftProcessorRegistration()
        {
            Register();
        }

        #endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            InputSystem.RegisterProcessor<MyValueShiftProcessor>();
        }
    }
    #endregion

    /// <summary>
    /// Example custom processor that adds a fixed offset to incoming float values.
    /// </summary>
    public class MyValueShiftProcessor : InputProcessor<float>
    {
        /// <summary>
        /// Number to add to incoming values.
        /// </summary>
        [Tooltip("Number to add to incoming values.")]
        public float valueShift = 0;

        /// <summary>
        /// Adds <see cref="valueShift"/> to <paramref name="value"/>.
        /// </summary>
        /// <param name="value">Value to process.</param>
        /// <param name="control">Control from which the value originates.</param>
        /// <returns>The shifted value.</returns>
        public override float Process(float value, InputControl control)
        {
            return value + valueShift;
        }
    }

    #region customizeUI
    #if UNITY_EDITOR
    /// <summary>
    /// Example custom Editor UI for <see cref="MyValueShiftProcessor"/>.
    /// </summary>
    public class MyValueShiftProcessorEditor : InputParameterEditor<MyValueShiftProcessor>
    {
        private GUIContent m_SliderLabel = new GUIContent("Shift By");

        /// <summary>
        /// Draws the UI in the Input Actions Editor window, which uses UI Toolkit.
        /// </summary>
        public override void OnDrawVisualElements(VisualElement root, Action onChangedCallback)
        {
            var slider = new Slider(m_SliderLabel.text, 0, 10) { value = target.valueShift };
            slider.RegisterValueChangedCallback(evt =>
            {
                target.valueShift = evt.newValue;
                // Notify the editor so that it saves the new value.
                onChangedCallback();
            });
            root.Add(slider);
        }

        /// <summary>
        /// Draws the UI where the Editor uses IMGUI, such as InputAction fields in the Inspector window.
        /// </summary>
        public override void OnGUI()
        {
            // The Input Actions Editor window uses OnDrawVisualElements instead.
            // Without this check, it displays the controls twice.
            if (!InputSystem.settings.useIMGUIEditorForAssets)
                return;

            target.valueShift = EditorGUILayout.Slider(m_SliderLabel,
                target.valueShift, 0, 10);
        }
    }
    #endif
    #endregion

    class ProcessorExamples : MonoBehaviour
    {
        void Start()
        {
            #region inputactionwithprocessor
            var action = new InputAction(processors: "myvalueshift(valueShift=2.3)");
            #endregion
        }

        void ConfigureProcessorBinding()
        {
            #region processorbindings
            var action = new InputAction();
            action.AddBinding("<Gamepad>/leftStick")
                .WithProcessor("invertVector2(invertX=false)");
            #endregion
        }

        void AddProcessor()
        {
            #region addprocessor
            var action = new InputAction(processors: "invertVector2(invertX=false)");
            #endregion
        }
    }
}
