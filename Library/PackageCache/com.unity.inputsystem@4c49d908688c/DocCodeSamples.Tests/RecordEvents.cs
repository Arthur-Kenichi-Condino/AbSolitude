namespace DocCodeSamples.Tests
{
    using UnityEngine;
    using UnityEngine.InputSystem.LowLevel;

    internal class RecordEvents
    {
        #region recordEvents
        InputEventTrace m_Trace;

        void StartRecording()
        {
            // To record events from one device only, pass the device to the constructor.
            m_Trace = new InputEventTrace();
            m_Trace.Enable();
        }

        // Call this method after the application has run for some frames.
        void ReadRecordedEvents()
        {
            foreach (InputEventPtr eventPtr in m_Trace)
                Debug.Log("Recorded event: " + eventPtr);

            // The trace allocates native memory, so dispose of it when you finish.
            m_Trace.Dispose();
        }
        #endregion

        #region writeAndLoadTrace
        void SaveTrace(InputEventTrace trace)
        {
            trace.WriteTo("mytrace.inputtrace");
        }

        InputEventTrace LoadTrace()
        {
            // Dispose of the loaded trace when you finish with it.
            return InputEventTrace.LoadFrom("mytrace.inputtrace");
        }
        #endregion
    }
}
