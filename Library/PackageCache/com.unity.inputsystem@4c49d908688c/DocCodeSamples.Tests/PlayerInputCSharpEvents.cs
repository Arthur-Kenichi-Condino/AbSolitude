using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Example script that responds to a PlayerInput component whose Behavior is set to
/// Invoke C# Events.
/// </summary>
[RequireComponent(typeof(PlayerInput))]
public class PlayerInputCSharpEventsExample : MonoBehaviour
{
    PlayerInput m_PlayerInput;
    Vector2 m_Move;

    void Awake()
    {
        m_PlayerInput = GetComponent<PlayerInput>();
    }

    void OnEnable()
    {
        // Subscribe to the events when the component is enabled.
        m_PlayerInput.onActionTriggered += OnActionTriggered;
        m_PlayerInput.onDeviceLost += OnDeviceLost;
    }

    void OnDisable()
    {
        // Unsubscribe when the component is disabled, so the events don't call a disabled script.
        m_PlayerInput.onActionTriggered -= OnActionTriggered;
        m_PlayerInput.onDeviceLost -= OnDeviceLost;
    }

    // onActionTriggered is called for every action on the player, in every phase
    // (started, performed, and canceled), so check the action name and the phase.
    void OnActionTriggered(InputAction.CallbackContext context)
    {
        switch (context.action.name)
        {
            case "Move":
                // Move triggers in every phase, so log the value only when it changes.
                var move = context.ReadValue<Vector2>();
                if (move != m_Move)
                {
                    m_Move = move;
                    Debug.Log("Move: " + m_Move);
                }
                break;
            case "Jump":
                if (context.performed)
                    Debug.Log("Jump");
                break;
        }
    }

    void OnDeviceLost(PlayerInput playerInput)
    {
        Debug.Log("A device was disconnected from " + playerInput.name);
    }
}
