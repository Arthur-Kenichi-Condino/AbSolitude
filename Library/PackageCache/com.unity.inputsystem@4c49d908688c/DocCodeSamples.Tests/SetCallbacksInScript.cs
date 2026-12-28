using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Example script that responds to the Jump action through callbacks.
/// </summary>
public class JumpCallbackExample : MonoBehaviour
{
    InputAction m_JumpAction;

    void Awake()
    {
        // Find the action once, and store the reference.
        m_JumpAction = InputSystem.actions.FindAction("Jump");
    }

    void OnEnable()
    {
        // Subscribe when the script is enabled.
        m_JumpAction.performed += OnJumpPerformed;
    }

    void OnDisable()
    {
        // Unsubscribe when the script is disabled, so the action doesn't call a disabled script.
        m_JumpAction.performed -= OnJumpPerformed;
    }

    // The Input System calls this method each time the Jump action is performed.
    void OnJumpPerformed(InputAction.CallbackContext context)
    {
        Debug.Log("Jump");
    }
}
