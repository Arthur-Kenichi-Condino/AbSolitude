#if UNITY_EDITOR
using System;
using System.Linq.Expressions;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace UnityEngine.InputSystem.Editor
{
    // Enum used to dictate if a state change should rebuild the Input Actions editor UI
    internal enum UIRebuildMode
    {
        None,
        Rebuild,
    }

    /// <summary>
    /// Identifies the elements that the index based selection in <see cref="InputActionsEditorState"/> points at,
    /// so that the selection can be recovered after the asset is modified outside of <see cref="StateContainer.Dispatch"/>.
    /// </summary>
    internal readonly struct SelectionAnchor
    {
        private readonly Guid m_ActionMapId;
        private readonly Guid m_ActionId;
        private readonly Guid m_BindingId;
        private readonly Guid m_BindingActionId;
        private readonly int m_ActionMapIndex;
        private readonly int m_ActionIndex;
        private readonly int m_BindingIndex;
        private readonly int m_BindingActionIndex;

        private SelectionAnchor(
            Guid actionMapId, int actionMapIndex,
            Guid actionId, int actionIndex,
            Guid bindingId, int bindingIndex,
            Guid bindingActionId, int bindingActionIndex)
        {
            m_ActionMapId = actionMapId;
            m_ActionMapIndex = actionMapIndex;
            m_ActionId = actionId;
            m_ActionIndex = actionIndex;
            m_BindingId = bindingId;
            m_BindingIndex = bindingIndex;
            m_BindingActionId = bindingActionId;
            m_BindingActionIndex = bindingActionIndex;
        }

        public static SelectionAnchor Capture(InputActionsEditorState state)
        {
            var actionMap = Selectors.GetSelectedActionMap(state);
            if (actionMap == null)
                return default;

            var action = Selectors.GetSelectedAction(state);
            var binding = state.selectionType == SelectionType.Binding ? Selectors.GetSelectedBinding(state) : null;

            // selectedActionIndex is not updated when a binding is selected, so anchor the binding's own action separately.
            var bindingAction = binding.HasValue ? Selectors.GetRelatedInputAction(state) : null;

            return new SelectionAnchor(
                GetId(actionMap.Value.wrappedProperty), state.selectedActionMapIndex,
                GetId(action?.wrappedProperty), state.selectedActionIndex,
                GetId(binding?.wrappedProperty), state.selectedBindingIndex,
                GetId(bindingAction?.wrappedProperty), bindingAction?.wrappedProperty.GetIndexOfArrayElement() ?? -1);
        }

        public InputActionsEditorState Resolve(InputActionsEditorState state)
        {
            var actionMaps = state.serializedObject?.FindProperty(nameof(InputActionAsset.m_ActionMaps));
            if (actionMaps == null || m_ActionMapId == Guid.Empty)
                return state;

            var actionMapIndex = GetIndex(actionMaps, m_ActionMapId);
            if (actionMapIndex < 0)
            {
                // The anchored action map is gone, so fall back to the map that preceded it.
                if (actionMaps.arraySize == 0)
                    return state.With(selectedActionMapIndex: -1, selectedActionIndex: -1, selectedBindingIndex: -1, selectionType: SelectionType.None);
                return state.SelectActionMap(GetFallbackIndex(m_ActionMapIndex, actionMaps.arraySize));
            }

            var actionMap = actionMaps.GetArrayElementAtIndex(actionMapIndex);
            var actions = actionMap.FindPropertyRelative(nameof(InputActionMap.m_Actions));
            var newState = state.With(selectedActionMapIndex: actionMapIndex);
            var actionIndex = GetIndex(actions, m_ActionId);
            if (actionIndex >= 0)
                newState = newState.With(selectedActionIndex: actionIndex);

            switch (state.selectionType)
            {
                case SelectionType.Binding:
                    return ResolveBinding(newState, actionMap, actions);

                case SelectionType.Action:
                    // The anchored action is gone, so fall back to the action that preceded it.
                    if (actionIndex < 0 && m_ActionId != Guid.Empty)
                        return newState.SelectAction(GetFallbackIndex(m_ActionIndex, actions.arraySize));
                    return newState;

                default:
                    return newState;
            }
        }

        private InputActionsEditorState ResolveBinding(InputActionsEditorState state, SerializedProperty actionMap, SerializedProperty actions)
        {
            var bindings = actionMap.FindPropertyRelative(nameof(InputActionMap.m_Bindings));
            var bindingIndex = GetIndex(bindings, m_BindingId);
            if (bindingIndex >= 0)
                return state.SelectBinding(bindingIndex);
            if (m_BindingId == Guid.Empty)
                return state;

            // The anchored binding is gone. If its action is gone too, fall back to the action that preceded it.
            var bindingActionIndex = GetIndex(actions, m_BindingActionId);
            if (bindingActionIndex < 0)
                return state.SelectAction(GetFallbackIndex(m_BindingActionIndex, actions.arraySize));

            // Otherwise fall back to the closest preceding binding of the same action.
            var actionName = actions.GetArrayElementAtIndex(bindingActionIndex)
                .FindPropertyRelative(nameof(InputAction.m_Name)).stringValue;
            for (var i = 0; i < bindings.arraySize; ++i)
            {
                if (bindings.GetArrayElementAtIndex(i).FindPropertyRelative("m_Action").stringValue != actionName)
                    continue;
                if (bindingIndex >= 0 && i >= m_BindingIndex)
                    break;
                bindingIndex = i;
            }

            if (bindingIndex < 0)
                return state.SelectAction(bindingActionIndex);
            if (new SerializedInputBinding(bindings.GetArrayElementAtIndex(bindingIndex)).isPartOfComposite)
                bindingIndex = InputActionSerializationHelpers.GetCompositeStartIndex(bindings, bindingIndex);
            return state.SelectBinding(bindingIndex);
        }

        private static int GetIndex(SerializedProperty arrayProperty, Guid id)
        {
            return id == Guid.Empty ? -1 : InputActionSerializationHelpers.GetIndex(arrayProperty, id);
        }

        private static int GetFallbackIndex(int previousIndex, int count)
        {
            return count > 0 ? Math.Clamp(previousIndex - 1, 0, count - 1) : -1;
        }

        private static Guid GetId(SerializedProperty element)
        {
            return element != null ? InputActionSerializationHelpers.GetId(element) : Guid.Empty;
        }
    }

    internal class StateContainer
    {
        public event Action<InputActionsEditorState, UIRebuildMode> StateChanged;

        private VisualElement m_RootVisualElement;
        private InputActionsEditorState m_State;
        private SelectionAnchor m_SelectionAnchor;
        public readonly string assetGUID;

        public StateContainer(InputActionsEditorState initialState, string assetGUID)
        {
            m_State = initialState;
            this.assetGUID = assetGUID;
        }

        public void Dispatch(Command command, UIRebuildMode editorRebuildMode = UIRebuildMode.Rebuild)
        {
            if (command == null)
                throw new ArgumentNullException(nameof(command));

            m_State = command(m_State);
            m_SelectionAnchor = SelectionAnchor.Capture(m_State);

            // why not just invoke the state changed event immediately you ask? The Dispatch method might have
            // been called from inside a UI element event handler and if we raised the event immediately, a view
            // might try to redraw itself *during* execution of the event handler.
            m_RootVisualElement.schedule.Execute(() =>
            {
                // catch exceptions here or the UIToolkit scheduled event will keep firing forever.
                try
                {
                    StateChanged?.Invoke(m_State, editorRebuildMode);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            });
        }

        public void Initialize(VisualElement rootVisualElement)
        {
            // We need to use a root element for the TrackSerializedObjectValue that is destroyed with the view.
            // Using a root element from the settings window would not enable the tracking callback to be destroyed or garbage collected.

            m_RootVisualElement = rootVisualElement;
            m_SelectionAnchor = SelectionAnchor.Capture(m_State);

            m_RootVisualElement.Unbind();
            m_RootVisualElement.TrackSerializedObjectValue(m_State.serializedObject, so =>
            {
                // Changes made outside of Dispatch, such as undo and redo, leave the selection indices pointing at whatever moved into those slots.
                m_State = m_SelectionAnchor.Resolve(m_State);
                m_SelectionAnchor = SelectionAnchor.Capture(m_State);
                StateChanged?.Invoke(m_State, UIRebuildMode.Rebuild);
            });
            StateChanged?.Invoke(m_State, UIRebuildMode.Rebuild);
            rootVisualElement.Bind(m_State.serializedObject);
        }

        /// <summary>
        /// Return a copy of the state.
        /// </summary>
        /// <remarks>
        /// It can sometimes be necessary to get access to the state outside of a state change event, like for example
        /// when creating views in response to UI click events. This method is for those times.
        /// </remarks>
        /// <returns></returns>
        public InputActionsEditorState GetState()
        {
            return m_State;
        }

        public void Bind<TValue>(Expression<Func<InputActionsEditorState, ReactiveProperty<TValue>>> expr,
            Action<InputActionsEditorState> propertyChangedCallback)
        {
            WhenChanged(expr, propertyChangedCallback);
            propertyChangedCallback(m_State);
        }

        public void Bind(Expression<Func<InputActionsEditorState, SerializedProperty>> expr,
            Action<SerializedProperty> serializedPropertyChangedCallback)
        {
            var propertyGetterFunc = WhenChanged(expr, serializedPropertyChangedCallback);
            serializedPropertyChangedCallback(propertyGetterFunc(m_State));
        }

        public Func<InputActionsEditorState, ReactiveProperty<TValue>> WhenChanged<TValue>(Expression<Func<InputActionsEditorState, ReactiveProperty<TValue>>> expr,
            Action<InputActionsEditorState> propertyChangedCallback)
        {
            var func = ExpressionUtils.CreateGetter(expr);
            if (func == null)
                throw new ArgumentException($"Couldn't get property info from expression.");

            var prop = func(m_State);
            if (prop == null)
                throw new InvalidOperationException($"ReactiveProperty {expr} has not been assigned.");

            prop.Changed += _ => propertyChangedCallback(m_State);

            return func;
        }

        public Func<InputActionsEditorState, SerializedProperty> WhenChanged(Expression<Func<InputActionsEditorState, SerializedProperty>> expr,
            Action<SerializedProperty> serializedPropertyChangedCallback)
        {
            var serializedPropertyGetter = ExpressionUtils.CreateGetter(expr);
            if (serializedPropertyGetter == null)
                throw new ArgumentException($"Couldn't get property info from expression.");

            var serializedProperty = serializedPropertyGetter(m_State);
            if (serializedProperty == null)
                throw new InvalidOperationException($"ReactiveProperty {expr} has not been assigned.");

            m_RootVisualElement.TrackPropertyValue(serializedProperty, serializedPropertyChangedCallback);
            return serializedPropertyGetter;
        }
    }
}

#endif
