namespace DocCodeSamples.Tests
{
    using UnityEngine;
    using UnityEngine.InputSystem;

    internal class LookUpBindings
    {
        void GetActionBindings(PlayerInput playerInput)
        {
            #region actionBindings
            // Get bindings of "fire" action.
            var fireBindings = playerInput.actions["fire"].bindings;
            #endregion
        }

        void GetActionMapBindings(PlayerInput playerInput)
        {
            #region actionMapBindings
            // Get all bindings in "gameplay" action map.
            var gameplayBindings = playerInput.actions.FindActionMap("gameplay").bindings;
            #endregion
        }

        void FindBindingIndices(PlayerInput playerInput)
        {
            #region bindingIndices
            // Find the binding in the "Keyboard" control scheme.
            var keyboardBindingIndex = playerInput.actions["fire"].GetBindingIndex(group: "Keyboard");

            // Find the first binding to the space key in the "gameplay" action map.
            var spaceBindingIndex = playerInput.actions.FindActionMap("gameplay").GetBindingIndex(
                new InputBinding { path = "<Keyboard>/space" });
            #endregion
        }

        void FindBindingForControl(PlayerInput playerInput)
        {
            #region bindingForControl
            // Find the binding that binds LMB to "fire". If there is no such binding,
            // bindingIndex will be -1.
            var fireAction = playerInput.actions["fire"];
            var bindingIndex = fireAction.GetBindingIndexForControl(Mouse.current.leftButton);
            if (bindingIndex == -1)
                Debug.Log("Fire is not bound to LMB of the current mouse.");
            #endregion
        }
    }
}
