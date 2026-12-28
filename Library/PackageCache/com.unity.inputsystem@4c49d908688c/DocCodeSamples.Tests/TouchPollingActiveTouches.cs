using UnityEngine;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

/// <summary>
/// Example script that reads all active touches every frame.
/// </summary>
public class ReadActiveTouchesExample : MonoBehaviour
{
    /// <summary>
    /// Logs the ID, screen position, and phase of each active touch.
    /// </summary>
    public void Update()
    {
        foreach (var touch in Touch.activeTouches)
            Debug.Log($"{touch.touchId}: {touch.screenPosition},{touch.phase}");
    }
}
