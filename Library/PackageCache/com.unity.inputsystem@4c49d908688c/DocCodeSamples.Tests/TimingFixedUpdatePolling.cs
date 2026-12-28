using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Example script that polls an action value in FixedUpdate.
/// </summary>
public class FixedUpdatePollingExample : MonoBehaviour
{
    InputAction moveAction;
    Rigidbody rigidBody;
    /// <summary>
    /// Force to apply to the Rigidbody per unit of move input.
    /// </summary>
    public float moveForce = 10;

    private void Start()
    {
        moveAction = InputSystem.actions.FindAction("move");
        rigidBody = GetComponent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        Vector2 moveInputValue = moveAction.ReadValue<Vector2>();
        rigidBody.AddForce(moveInputValue * moveForce);
    }
}
