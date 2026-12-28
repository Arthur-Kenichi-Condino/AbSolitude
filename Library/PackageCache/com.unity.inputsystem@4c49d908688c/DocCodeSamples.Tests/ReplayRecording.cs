namespace DocCodeSamples.Tests
{
    #region replayTrace
    using UnityEngine;
    using UnityEngine.InputSystem.LowLevel;

    public class ReplayRecording : MonoBehaviour
    {
        InputEventTrace.ReplayController m_ReplayController;

        public void ReplayTrace(InputEventTrace trace)
        {
            // Dispose of any earlier replay first, to remove the devices it created.
            DisposeReplayController();

            m_ReplayController = trace.Replay()
                // Create new devices for the replay, instead of sending events to the recorded devices.
                .WithAllDevicesMappedToNewInstances()
                // Replay the events with their original timing.
                .PlayAllEventsAccordingToTimestamps();
        }

        void LateUpdate()
        {
            // Dispose of the controller after the frame that processes the last events.
            if (m_ReplayController != null && m_ReplayController.finished)
                DisposeReplayController();
        }

        void OnDestroy()
        {
            DisposeReplayController();
        }

        void DisposeReplayController()
        {
            // Disposing of the controller removes the devices it created.
            m_ReplayController?.Dispose();
            m_ReplayController = null;
        }
    }
    #endregion
}
