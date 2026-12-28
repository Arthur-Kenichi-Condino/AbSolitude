using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Example script that responds to a jump in Update for minimum latency, and applies physics in FixedUpdate.
/// </summary>
public class MinimumLatencyJumpExample : MonoBehaviour
{
    InputAction jumpAction;
    bool jumpPressed;

    private void Start()
    {
        jumpAction = InputSystem.actions.FindAction("Jump");
    }

    private void Update()
    {
        // at high FPS, it’s fastest to read actions here:

        // read discrete jump pressed event here:
        if (jumpAction.WasPressedThisFrame())
        {
            // start jump animation here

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
