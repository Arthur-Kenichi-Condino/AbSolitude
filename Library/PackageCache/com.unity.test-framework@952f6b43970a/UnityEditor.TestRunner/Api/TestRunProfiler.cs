using System;
using System.Collections.Generic;
using System.Threading;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.UnityTestProtocol;

namespace UnityEditor.TestTools.TestRunner.Api
{
    /// <summary>
    /// Lets packages and test code report named timing spans (e.g. how long a setup step took)
    /// into the run's performance trace.
    /// </summary>
    /// <remarks>
    /// No-op outside test automation. For phase-level timings, not per-frame instrumentation. A
    /// scope stays the parent across an await or a Task.Run, and several flows can open spans
    /// under the same scope at once. A domain reload destroys the call stack; a scope still open
    /// on the reloading thread, and anything nested under it, is closed as failed.
    /// </remarks>
    /// <example>
    /// <code>
    /// using (var span = TestRunProfiler.BeginSpan("mypackage.setup"))
    /// {
    ///     DoSetup();
    ///     span.SetAttribute("mypackage.item_count", itemCount.ToString());
    /// }
    /// </code>
    /// </example>
    internal static class TestRunProfiler
    {
        static TestRunProfiler()
        {
            AssemblyReloadEvents.beforeAssemblyReload += CloseOpenScopesBeforeReload;
        }

        // AsyncLocal, not [ThreadStatic]: a scope must stay the parent across an await/Task.Run.
        private static readonly AsyncLocal<TestRunProfilerSpan> s_CurrentSpan =
            new AsyncLocal<TestRunProfilerSpan>();

        // Guards Closed and the open-child lists, which concurrent flows share.
        private static readonly object s_TreeLock = new object();

        private static IUtpLogger s_Logger;
        private static bool? s_ForcedActive; // test seam

        /// <summary>Whether spans are currently reported.</summary>
        public static bool IsActive => s_ForcedActive ?? UnityTestProtocolStarter.IsEnabled();

        /// <summary>
        /// Starts a named span. Dispose the scope to end it. Nested scopes become children in the
        /// trace. Returns an inert scope when <see cref="IsActive"/> is false.
        /// </summary>
        /// <param name="name">The span name, e.g. <c>mypackage.setup</c>. Namespace it to your package.</param>
        /// <returns>The open span. Dispose it to end the span.</returns>
        public static TestRunProfilerSpan BeginSpan(string name)
        {
            if (string.IsNullOrEmpty(name))
                throw new ArgumentException("A span needs a non-empty name.", nameof(name));
            if (!IsActive)
                return TestRunProfilerSpan.Inactive;

            var spanId = Guid.NewGuid().ToString();
            TestRunProfilerSpan span;
            // Atomic with the parent's own close, or a span could attach to an ancestor that ended.
            lock (s_TreeLock)
            {
                var parent = NearestOpenSpan(s_CurrentSpan.Value);
                span = new TestRunProfilerSpan(name, spanId, parent);
                parent?.AddOpenChild(span);
            }
            s_CurrentSpan.Value = span;

            Log(() => new TestRunProfilerSpanMessage
            {
                phase = "Begin",
                name = name,
                spanId = spanId,
                parentSpanId = span.ParentSpanId,
            });

            return span;
        }

        /// <summary>Reports a span whose timing was measured elsewhere, as a Begin/End pair with explicit
        /// timestamps. Nests under the currently open <see cref="BeginSpan"/> scope, if any.</summary>
        /// <param name="name">The span name. Namespace it to your package.</param>
        /// <param name="startUtc">Span start (UTC).</param>
        /// <param name="endUtc">Span end (UTC).</param>
        /// <param name="attributes">Optional string-valued attributes.</param>
        public static void RecordSpan(string name, DateTime startUtc, DateTime endUtc,
            IEnumerable<KeyValuePair<string, string>> attributes = null)
        {
            if (string.IsNullOrEmpty(name))
                throw new ArgumentException("A span needs a non-empty name.", nameof(name));
            // DateTime's comparison ignores Kind, so normalize like ToUnixMs before comparing.
            if (NormalizeToUtc(endUtc) < NormalizeToUtc(startUtc))
                throw new ArgumentException("endUtc can't be before startUtc.", nameof(endUtc));
            if (!IsActive)
                return;

            var spanId = Guid.NewGuid().ToString();
            var parentSpanId = CurrentOpenSpanId();
            // The caller's instants, not wire time: the two messages are logged back-to-back.
            var duration = (ulong)(NormalizeToUtc(endUtc) - NormalizeToUtc(startUtc)).TotalMilliseconds;

            Log(() => new TestRunProfilerSpanMessage
            {
                phase = "Begin",
                name = name,
                spanId = spanId,
                parentSpanId = parentSpanId,
                startMs = ToUnixMs(startUtc),
            });

            // Outside Log's try/catch: a throwing enumerable must degrade to no attributes, not drop the End.
            List<TestRunProfilerSpanAttributeData> endAttributes;
            try
            {
                endAttributes = ToAttributeData(attributes);
            }
            catch (Exception)
            {
                endAttributes = null;
            }

            Log(() => new TestRunProfilerSpanMessage
            {
                phase = "End",
                name = name,
                spanId = spanId,
                parentSpanId = parentSpanId,
                attributes = endAttributes,
                endMs = ToUnixMs(endUtc),
                duration = duration,
            });
        }

        internal static void EndSpan(TestRunProfilerSpan span)
        {
            List<TestRunProfilerSpan> descendants;
            lock (s_TreeLock)
            {
                // An ancestor's out-of-order Dispose already logged this span's End.
                if (span.Closed)
                    return;
                span.Closed = true;
                span.Parent?.RemoveOpenChild(span);
                descendants = CloseOpenDescendants(span);
            }

            // Before this span's own End: to the consumer, a later descendant End is an orphan.
            if (descendants != null)
            {
                foreach (var descendant in descendants)
                    Log(() => descendant.ToEndMessage(null, true, "Ancestor span disposed while this span was still open."));
            }

            // Outside Log's try/catch: SetAttribute isn't synchronized with Dispose, so a racing
            // caller can make this enumeration throw. Must still degrade to no attributes rather
            // than drop the End.
            List<TestRunProfilerSpanAttributeData> attributes;
            try
            {
                attributes = ToAttributeData(span.AttributesOrNull);
            }
            catch (Exception)
            {
                attributes = null;
            }

            Log(() => span.ToEndMessage(attributes, span.Failed, span.FailureReason));

            // Hygiene only: NearestOpenSpan is what keeps a closed span from parenting a new one.
            if (s_CurrentSpan.Value == span)
                s_CurrentSpan.Value = span.Parent;
        }

        // Must hold s_TreeLock. Reversed level order, so no span is listed after its own parent.
        private static List<TestRunProfilerSpan> CloseOpenDescendants(TestRunProfilerSpan span)
        {
            var children = span.TakeOpenChildren();
            if (children == null)
                return null;

            var closed = new List<TestRunProfilerSpan>(children);
            for (var i = 0; i < closed.Count; i++)
            {
                closed[i].Closed = true;
                var grandChildren = closed[i].TakeOpenChildren();
                if (grandChildren != null)
                    closed.AddRange(grandChildren);
            }

            closed.Reverse();
            return closed;
        }

        // Runs on the reloading thread: a scope with no open ancestor on that flow is invisible here.
        internal static void CloseOpenScopesBeforeReload()
        {
            List<TestRunProfilerSpan> open = null;
            lock (s_TreeLock)
            {
                for (var span = s_CurrentSpan.Value; span != null; span = span.Parent)
                {
                    if (span.Closed)
                        continue;
                    // Each is unlinked as it closes, so an ancestor's remaining children are
                    // whatever another flow opened under it.
                    var descendants = CloseOpenDescendants(span);
                    span.Closed = true;
                    span.Parent?.RemoveOpenChild(span);
                    open ??= new List<TestRunProfilerSpan>();
                    if (descendants != null)
                        open.AddRange(descendants);
                    open.Add(span);
                }
            }
            s_CurrentSpan.Value = null;

            if (open == null)
                return;

            foreach (var span in open)
                Log(() => span.ToEndMessage(null, true, "Span was still open when a domain reload started."));
        }

        // Must hold s_TreeLock: reads Closed.
        private static TestRunProfilerSpan NearestOpenSpan(TestRunProfilerSpan span)
        {
            while (span != null && span.Closed)
                span = span.Parent;
            return span;
        }

        private static string CurrentOpenSpanId()
        {
            lock (s_TreeLock)
                return NearestOpenSpan(s_CurrentSpan.Value)?.SpanId;
        }

        private static void Log(Func<TestRunProfilerSpanMessage> buildMessage)
        {
            try
            {
                (s_Logger ??= new UtpDebugLogger()).Log(buildMessage());
            }
            catch (Exception)
            {
            }
        }

        private static List<TestRunProfilerSpanAttributeData> ToAttributeData(IEnumerable<KeyValuePair<string, string>> attributes)
        {
            if (attributes == null)
                return null;

            var data = new List<TestRunProfilerSpanAttributeData>();
            foreach (var attribute in attributes)
            {
                if (!string.IsNullOrEmpty(attribute.Key))
                    data.Add(new TestRunProfilerSpanAttributeData { key = attribute.Key, value = attribute.Value });
            }

            return data.Count > 0 ? data : null;
        }

        private static DateTime NormalizeToUtc(DateTime time) =>
            time.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(time, DateTimeKind.Utc) : time.ToUniversalTime();

        private static ulong ToUnixMs(DateTime time)
        {
            var ms = new DateTimeOffset(NormalizeToUtc(time)).ToUnixTimeMilliseconds();
            return ms <= 0 ? 0UL : (ulong)ms;
        }

        internal static void OverrideForTests(IUtpLogger logger, bool? forceActive)
        {
            s_Logger = logger;
            s_ForcedActive = forceActive;
            s_CurrentSpan.Value = null;
        }
    }
}
