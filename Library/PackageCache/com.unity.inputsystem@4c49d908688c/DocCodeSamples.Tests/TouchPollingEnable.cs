using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;

/// <summary>
/// Example script that enables the enhanced touch API.
/// </summary>
public class EnableEnhancedTouchExample : MonoBehaviour
{
    void Awake()
    {
        // You can also call this from any RuntimeInitializeOnLoadMethod code.
        EnhancedTouchSupport.Enable();
    }
}
