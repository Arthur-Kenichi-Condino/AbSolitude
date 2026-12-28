using System;
using System.Collections.Generic;
using UnityEditor.TestTools.TestRunner.UnityTestProtocol;

namespace UnityEditor.TestTools.TestRunner.Api
{
    /// <summary>An open span started with <see cref="TestRunProfiler.BeginSpan"/>. Dispose it to end the span.</summary>
    internal sealed class TestRunProfilerSpan : IDisposable
    {
        internal static readonly TestRunProfilerSpan Inactive = new TestRunProfilerSpan(null, null, null);

        private List<KeyValuePair<string, string>> m_Attributes;
        private List<TestRunProfilerSpan> m_OpenChildren;

        internal TestRunProfilerSpan(string name, string spanId, TestRunProfilerSpan parent)
        {
            Name = name;
            SpanId = spanId;
            Parent = parent;
        }

        internal string Name { get; }
        internal string SpanId { get; }
        internal TestRunProfilerSpan Parent { get; }
        internal string ParentSpanId => Parent?.SpanId;
        internal bool Failed { get; private set; }
        internal string FailureReason { get; private set; }
        internal IEnumerable<KeyValuePair<string, string>> AttributesOrNull => m_Attributes;

        // Closed and the open-child list are only touched under TestRunProfiler's tree lock.
        internal bool Closed { get; set; }

        internal void AddOpenChild(TestRunProfilerSpan child) =>
            (m_OpenChildren ??= new List<TestRunProfilerSpan>()).Add(child);

        internal void RemoveOpenChild(TestRunProfilerSpan child) => m_OpenChildren?.Remove(child);

        internal List<TestRunProfilerSpan> TakeOpenChildren()
        {
            var children = m_OpenChildren;
            m_OpenChildren = null;
            return children;
        }

        internal TestRunProfilerSpanMessage ToEndMessage(List<TestRunProfilerSpanAttributeData> attributes, bool failed, string failureReason) =>
            new TestRunProfilerSpanMessage
            {
                phase = "End",
                name = Name,
                spanId = SpanId,
                parentSpanId = ParentSpanId,
                attributes = attributes,
                failed = failed,
                failureReason = failureReason,
            };

        /// <summary>Attaches a string-valued attribute to the span (last write per key wins downstream).</summary>
        /// <param name="key">The attribute key. Namespace it to your package, e.g. <c>mypackage.item_count</c>.</param>
        /// <param name="value">The attribute value.</param>
        public void SetAttribute(string key, string value)
        {
            if (SpanId == null || string.IsNullOrEmpty(key))
                return;
            (m_Attributes ??= new List<KeyValuePair<string, string>>()).Add(new KeyValuePair<string, string>(key, value));
        }

        /// <summary>Marks the span as failed, with an optional reason.</summary>
        /// <param name="failureReason">Why the span failed. Optional.</param>
        public void SetFailed(string failureReason = null)
        {
            if (SpanId == null)
                return;
            Failed = true;
            FailureReason = failureReason;
        }

        /// <summary>Ends the span. Idempotent: a second Dispose, or one racing another thread's, is ignored.</summary>
        public void Dispose()
        {
            if (SpanId == null)
                return;
            TestRunProfiler.EndSpan(this);
        }
    }
}
