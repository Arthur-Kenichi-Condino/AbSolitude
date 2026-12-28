namespace DocCodeSamples.Tests
{
    #region generate-cs-api
    using UnityEngine;
    using UnityEngine.InputSystem;

    /// <summary>
    /// Example script showing how to consume a C# class generated from an
    /// .inputactions asset via the "Generate C# Class" option.
    /// </summary>
    public class MyPlayerScript : MonoBehaviour, MyPlayerControls.IGameplayActions
    {
        // MyPlayerControls is the C# class that the Input System generated.
        // It contains the data from the .inputactions asset, and looks up all the
        // maps and actions automatically.
        MyPlayerControls controls;

        void Awake()
        {
            controls = new MyPlayerControls();
            // Receive callbacks for the actions in the "gameplay" action map.
            controls.gameplay.AddCallbacks(this);
        }

        void OnEnable()
        {
            controls.gameplay.Enable();
        }

        void OnDisable()
        {
            controls.gameplay.Disable();
        }

        void OnDestroy()
        {
            controls.gameplay.RemoveCallbacks(this);
            controls.Dispose();
        }

        // Called when the "use" action is started, performed, or canceled.
        public void OnUse(InputAction.CallbackContext context)
        {
            if (context.performed)
            {
                // 'Use' code here.
            }
        }

        // Called when the "move" action is started, performed, or canceled.
        public void OnMove(InputAction.CallbackContext context)
        {
            Vector2 move = context.ReadValue<Vector2>();
            // 'Move' code here.
        }
    }
    #endregion
}
