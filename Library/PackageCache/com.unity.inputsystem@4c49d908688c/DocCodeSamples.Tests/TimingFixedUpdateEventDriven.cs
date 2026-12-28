using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Example script that stores input from a PlayerInput event and applies it in FixedUpdate.
/// </summary>
public class FixedUpdateEventDrivenExample : MonoBehaviour
{
    Vector2 moveInputValue;
    Rigidbody rigidBody;
    /// <summary>
    /// Force to apply to the Rigidbody per unit of move input.
    /// </summary>
    public float moveForce = 10;

    private void Start()
    {
        rigidBody = GetComponent<Rigidbody>();
    }

    /// <summary>
    /// Stores the move input value from a PlayerInput event.
    /// </summary>
    /// <param name="context">Callback context of the move action.</param>
    public void OnMove(InputAction.CallbackContext context)
    {
        // in the event callback, we store the input value
        moveInputValue = context.ReadValue<Vector2>();
    }

    private void FixedUpdate()
    {
        // in fixed update, we use the stored value for
        // applying physics forces
        rigidBody.AddForce(moveInputValue * moveForce);
    }
}
