using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Example script that tracks the device that the player most recently used to perform an action.
/// </summary>
public class FindActiveDeviceExample : MonoBehaviour
{
    InputDevice m_LastDevice;

    void OnEnable()
    {
        InputSystem.onActionChange += OnActionChange;
    }

    void OnDisable()
    {
        InputSystem.onActionChange -= OnActionChange;
    }

    void OnActionChange(object obj, InputActionChange change)
    {
        if (change != InputActionChange.ActionPerformed)
            return;

        // For action changes, obj is the InputAction that changed.
        var action = (InputAction)obj;
        var control = action.activeControl;
        if (control == null)
            return;

        // Pass-through actions perform on every value change, including when a
        // control returns to its default value. For example, a pass-through action
        // bound to <Pointer>/delta performs when the delta resets to zero, even if
        // the user didn't move the mouse. Ignore those changes.
        if (action.type == InputActionType.PassThrough && !control.IsActuated())
            return;

        var device = control.device;
        if (device == m_LastDevice)
            return;

        m_LastDevice = device;

        Debug.Log("The player is now using " + device.displayName);
    }
}
