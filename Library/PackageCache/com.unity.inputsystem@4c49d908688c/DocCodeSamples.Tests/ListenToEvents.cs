namespace DocCodeSamples.Tests
{
    using UnityEngine;
    using UnityEngine.InputSystem;
    using UnityEngine.InputSystem.Utilities;

    internal class ListenToEvents
    {
        void SubscribeToEvents()
        {
            #region onEvent
            InputSystem.onEvent +=
                (eventPtr, device) =>
                {
                    Debug.Log($"Received event for {device}");
                };
            #endregion
        }

        void WaitForButtonPress()
        {
            #region firstButtonPress
            // Wait for first button press on a gamepad.
            InputSystem.onEvent
                .ForDevice<Gamepad>()
                .Where(e => e.HasButtonPress())
                .CallOnce(eventPtr => Debug.Log($"Button {eventPtr.GetFirstButtonPressOrNull()} pressed"));
            #endregion
        }

        void LogChangedControls()
        {
            #region changedControls
            InputSystem.onEvent
                .Call(eventPtr =>
                {
                    foreach (var control in eventPtr.EnumerateChangedControls())
                        Debug.Log($"Control {control} changed value to {control.ReadValueFromEventAsObject(eventPtr)}");
                });
            #endregion
        }
    }
}
