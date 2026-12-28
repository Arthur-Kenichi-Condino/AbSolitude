using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

class BindingConflictsExample
{
    public void Example()
    {
        #region bindingConflicts
        // Resolve overlapping bindings by action priority.
        InputSystem.settings.shortcutKeysUseActionPriority = true;

        // Create two actions in the same map.
        var map = new InputActionMap();
        var bAction = map.AddAction("B");
        var shiftbAction = map.AddAction("ShiftB");

        // Bind one of the actions to 'B' and the other to 'SHIFT+B'.
        bAction.AddBinding("<Keyboard>/b");
        shiftbAction.AddCompositeBinding("OneModifier")
            .With("Modifier", "<Keyboard>/shift")
            .With("Binding", "<Keyboard>/b");

        // Give SHIFT+B a higher priority than B so that it consumes the B press.
        shiftbAction.Priority = 10;

        // Print something to the console when the actions are triggered.
        bAction.performed += _ => Debug.Log("B action performed");
        shiftbAction.performed += _ => Debug.Log("SHIFT+B action performed");

        // Start listening to input.
        map.Enable();

        var keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();

        // The left shift key on the keyboard is pressed (here, we manually
        // press it by queueing a state event for the keyboard).
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftShift));
        InputSystem.Update();

        // And then the B is pressed. This is a valid input for both
        // bAction as well as shiftbAction.
        //
        // shiftbAction, which has the higher priority, processes first.
        // In response, it performs the action (the `performed` callback being invoked)
        // and consumes the input. bAction stays silent because it's skipped.
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftShift, Key.B));
        InputSystem.Update();
        #endregion
    }
}
