namespace DocCodeSamples.Tests
{
    using UnityEngine;
    using UnityEngine.InputSystem;
    using UnityEngine.InputSystem.Controls;
    using UnityEngine.InputSystem.LowLevel;
    using TouchPhase = UnityEngine.InputSystem.TouchPhase;

    internal class CreateEvents
    {
        void QueueStateEvents()
        {
            #region stateEvents
            // Mouse.
            InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = new Vector2(123, 234) });

            // Keyboard.
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.LeftCtrl, Key.A));
            #endregion
        }

        void QueueTouchEvents()
        {
            #region touchStateEvents
            // Start touch.
            InputSystem.QueueStateEvent(Touchscreen.current,
                new TouchState { touchId = 1, phase = TouchPhase.Began, position = new Vector2(123, 234) });

            // Move touch.
            InputSystem.QueueStateEvent(Touchscreen.current,
                new TouchState { touchId = 1, phase = TouchPhase.Moved, position = new Vector2(234, 345) });

            // End touch.
            InputSystem.QueueStateEvent(Touchscreen.current,
                new TouchState { touchId = 1, phase = TouchPhase.Ended, position = new Vector2(123, 234) });
            #endregion
        }

        void QueueEventFromDeviceState(InputDevice myDevice)
        {
            #region stateEventFromDevice
            // `StateEvent.From` creates a temporary buffer in unmanaged memory that holds
            // a state event large enough for the given device and contains a memory
            // copy of the device's current state.
            InputEventPtr eventPtr;
            using (StateEvent.From(myDevice, out eventPtr))
            {
                ((AxisControl)myDevice["myControl"]).WriteValueIntoEvent(0.5f, eventPtr);
                InputSystem.QueueEvent(eventPtr);
            }
            #endregion
        }

        void SendDeltaStateEvent()
        {
            #region deltaStateEvent
            // Send event to update leftStick on the gamepad.
            InputSystem.QueueDeltaStateEvent(Gamepad.current.leftStick,
                new Vector2(0.123f, 0.234f));
            #endregion
        }
    }
}
