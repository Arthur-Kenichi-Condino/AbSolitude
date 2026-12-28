using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Example script demonstrating the full actions-based workflow.
/// </summary>
public class Example : MonoBehaviour
{
    // Store the action references.
    InputAction moveAction;
    InputAction jumpAction;

    private void Start()
    {
        // Find the references to the "Move" and "Jump" actions
        moveAction = InputSystem.actions.FindAction("Move");
        jumpAction = InputSystem.actions.FindAction("Jump");
    }

    void Update()
    {
        // Read the "Move" action value, which is a 2D vector
        // and the "Jump" action state, which is a boolean value

        Vector2 moveValue = moveAction.ReadValue<Vector2>();
        // Your movement code here.

        if (jumpAction.IsPressed())
        {
            // Your jump code here.
        }
    }
}
