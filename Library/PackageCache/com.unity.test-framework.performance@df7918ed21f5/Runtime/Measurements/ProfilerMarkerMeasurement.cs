using System;
using System.Collections.Generic;
using Unity.PerformanceTesting.Runtime;
using Unity.Profiling;
using UnityEngine;

namespace Unity.PerformanceTesting.Measurements
{
    class ProfilerMarkerMeasurement : IDisposable
    {
        private readonly bool m_AverageSampleMeasurement;
        bool m_DisposedValue;
        bool m_RecordingStarted;

        protected struct RecordedSampleGroup
        {
            public SampleGroup SampleGroup;
            public ProfilerRecorder ProfilerRecorder;
            public bool HasHeldBackFirstFrame;
            public long HeldBackValue;
            public long HeldBackCount;
            public int FirstSampleIndex;
        }

        protected readonly List<RecordedSampleGroup> m_SampleGroups = new List<RecordedSampleGroup>();

        public ProfilerMarkerMeasurement(bool averageSampleMeasurement)
        {
            m_AverageSampleMeasurement = averageSampleMeasurement;
        }

        public void AddProfilerSampleGroup(IEnumerable<SampleGroup> sampleGroups)
        {
            foreach (var sampleGroup in sampleGroups)
            {
                AddProfilerSample(sampleGroup);
            }
        }

        public void AddProfilerSample(SampleGroup sampleGroup)
        {
            m_SampleGroups.Add(new RecordedSampleGroup { SampleGroup = sampleGroup });
        }

        /// <summary>
        /// Creates and starts the recorders for all registered sample groups. Samples produced by the
        /// measured markers before this call are not part of the measurement, which allows warmup
        /// iterations to be excluded from the reported values.
        /// </summary>
        public void StartRecording()
        {
            if (m_RecordingStarted)
                return;
            m_RecordingStarted = true;

            for (var i = 0; i < m_SampleGroups.Count; i++)
            {
                var sampleGroup = m_SampleGroups[i];
                sampleGroup.ProfilerRecorder = new ProfilerRecorder(sampleGroup.SampleGroup.Name, 1,
                    ProfilerRecorderOptions.WrapAroundWhenCapacityReached | ProfilerRecorderOptions.SumAllSamplesInFrame | ProfilerRecorderOptions.StartImmediately);
                m_SampleGroups[i] = sampleGroup;
            }
        }

        /// <summary>
        /// Holds back the first recorded frame instead of reporting it, and reports it together with the sample taken
        /// when the recorders are stopped, at the position of this measurement's first sample. The recording starts and
        /// stops partway through a frame, so the end of the first frame and the start of the last frame together form
        /// one full frame.
        /// </summary>
        /// <returns>False if no frame has been recorded yet, in which case nothing is held back.</returns>
        public bool HoldBackPartialFirstFrame()
        {
            var heldBack = false;
            for (var i = 0; i < m_SampleGroups.Count; i++)
            {
                var sampleGroup = m_SampleGroups[i];
                if (!sampleGroup.ProfilerRecorder.Valid || sampleGroup.ProfilerRecorder.Count == 0)
                    continue;

                var sample = sampleGroup.ProfilerRecorder.GetSample(0);
                var activeSampleGroup = PerformanceTest.GetSampleGroup(sampleGroup.SampleGroup.Name);
                sampleGroup.HasHeldBackFirstFrame = true;
                sampleGroup.HeldBackValue = sample.Value;
                sampleGroup.HeldBackCount = sample.Count;
                sampleGroup.FirstSampleIndex = activeSampleGroup?.Samples.Count ?? 0;
                m_SampleGroups[i] = sampleGroup;
                heldBack = true;
            }

            return heldBack;
        }

        public void SampleProfilerSamples(bool stopRecorders = false)
        {
            foreach (var sampleGroup in m_SampleGroups)
            {
                // Validate that the recorder is attached to a valid marker. This check must stay ahead of
                // any Stop/GetSample call: it also skips recorders that were never started (default handle),
                // on which Stop would throw InvalidOperationException
                if (!sampleGroup.ProfilerRecorder.Valid)
                {
                    Debug.LogError($"ProfilerMarker measurement is attached to invalid marker \"{sampleGroup.SampleGroup.Name}\"! Ensure the marker is created at the time of the measurement");
                    continue;
                }

                if (stopRecorders)
                    sampleGroup.ProfilerRecorder.Stop();

                var delta = 0.0;
                var addHeldBackFrame = stopRecorders && sampleGroup.HasHeldBackFirstFrame;
                var value = addHeldBackFrame ? sampleGroup.HeldBackValue : 0;
                var count = addHeldBackFrame ? sampleGroup.HeldBackCount : 0;
                if (sampleGroup.ProfilerRecorder.Count > 0)
                {
                    var sample = sampleGroup.ProfilerRecorder.GetSample(0);
                    value += sample.Value;
                    count += sample.Count;
                }

                // Record the last recorded value if present, otherwise use 0.
                if (count > 0)
                {
                    var sampleCount = m_AverageSampleMeasurement ? count : 1;
                    var totalTimeNs = value / sampleCount;
                    delta = Utils.ConvertSample(SampleUnit.Nanosecond, sampleGroup.SampleGroup.Unit, totalTimeNs);
                }

                if (addHeldBackFrame)
                    Measure.CustomAt(sampleGroup.SampleGroup, sampleGroup.FirstSampleIndex, delta);
                else
                    Measure.Custom(sampleGroup.SampleGroup, delta);
            }
        }

        public void StopAndSampleRecorders() => SampleProfilerSamples(true);

        protected virtual void Dispose(bool disposing)
        {
            if (m_DisposedValue)
                return;

            foreach (var sampleGroup in m_SampleGroups)
            {
                sampleGroup.ProfilerRecorder.Dispose();
            }

            m_DisposedValue = true;
        }

        ~ProfilerMarkerMeasurement()
        {
            // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
            Dispose(disposing: false);
        }

        public void Dispose()
        {
            // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }
    }
}
