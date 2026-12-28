using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Example script demonstrating the direct workflow of polling devices in <c>Update</c>.
/// </summary>
public class MyPlayerScript : MonoBehaviour
{
    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
        {
            Debug.Log("Jump");
        }

        var gamepad = Gamepad.current;
        if (gamepad == null)
        {
            return; // No gamepad connected.
        }

        if (gamepad.rightTrigger.wasPressedThisFrame)
        {
            Debug.Log("Use");
        }

        Vector2 move = gamepad.leftStick.ReadValue();
        if (move != Vector2.zero)
        {
            Debug.Log($"Move: {move}");
        }
    }
}
