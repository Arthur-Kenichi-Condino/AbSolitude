using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Example script that reads a discrete jump input in Update and applies it in FixedUpdate.
/// </summary>
public class JumpInFixedUpdateExample : MonoBehaviour
{
    InputAction jumpAction;
    bool jumpPressed;

    private void Start()
    {
        jumpAction = InputSystem.actions.FindAction("Jump");
    }

    private void Update()
    {
        // read discrete jump pressed event here:
        if (jumpAction.WasPressedThisFrame())
        {
            // set this variable to true, for use in FixedUpdate
            jumpPressed = true;
        }
    }

    void FixedUpdate()
    {
        if (jumpPressed)
        {
            // apply jump physics here

            // set the variable to false so that the jump pressed physics are only applied once
            jumpPressed = false;
        }
    }
}
