namespace DocCodeSamples.Tests
{
    using UnityEngine.InputSystem;
    using UnityEngine.InputSystem.LowLevel;

    internal class ReadStateEvents
    {
        void ReadLeftStickFromStateEvents()
        {
            #region readStateEvent
            InputSystem.onEvent +=
                (eventPtr, device) =>
                {
                    // Ignore anything that isn't a state event.
                    if (!eventPtr.IsA<StateEvent>() && !eventPtr.IsA<DeltaStateEvent>())
                        return;

                    var gamepad = device as Gamepad;
                    if (gamepad == null)
                    {
                        // Event isn't for a gamepad or device ID is no longer valid.
                        return;
                    }

                    var leftStickValue = gamepad.leftStick.ReadValueFromEvent(eventPtr);
                };
            #endregion
        }
    }
}
