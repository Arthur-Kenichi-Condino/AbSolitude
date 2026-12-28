using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Example script that logs the name of the GameObject that the user clicks or touches.
/// </summary>
public class DetectClicksOnGameObjectsExample : MonoBehaviour
{
    void Update()
    {
        // Pointer.current is the mouse, pen, or touchscreen that the user used most recently.
        var pointer = Pointer.current;
        if (pointer == null || !pointer.press.wasPressedThisFrame)
            return;

        // Cast a ray from the camera through the pointer position.
        var ray = Camera.main.ScreenPointToRay(pointer.position.ReadValue());
        if (Physics.Raycast(ray, out var hit))
            Debug.Log("Clicked " + hit.collider.gameObject.name);
    }
}
