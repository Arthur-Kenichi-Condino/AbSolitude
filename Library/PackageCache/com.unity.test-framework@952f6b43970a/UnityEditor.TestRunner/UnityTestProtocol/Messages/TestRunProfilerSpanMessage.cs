using System;
using System.Collections.Generic;

namespace UnityEditor.TestTools.TestRunner.UnityTestProtocol
{
    // Emitted by TestRunProfiler as a Begin/End pair.
    [Serializable]
    internal class TestRunProfilerSpanMessage : Message
    {
        public TestRunProfilerSpanMessage()
        {
            type = "TestRunProfilerSpan";
        }

        public string name;
        public string spanId;
        public string parentSpanId;
        public List<TestRunProfilerSpanAttributeData> attributes;
        public bool failed;
        public string failureReason;
        // Unix epoch milliseconds. Nonzero only on a back-dated RecordSpan message.
        public ulong startMs;
        public ulong endMs;
        // Milliseconds. Set only by RecordSpan, whose Begin/End pair is logged back-to-back.
        public ulong duration;
    }

    [Serializable]
    internal class TestRunProfilerSpanAttributeData
    {
        public string key;
        public string value;
    }
}
