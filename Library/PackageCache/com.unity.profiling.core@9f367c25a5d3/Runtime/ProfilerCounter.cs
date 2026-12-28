using System;
using System.Diagnostics;
using System.Diagnostics.Contracts;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Profiling.LowLevel;
using Unity.Profiling.LowLevel.Unsafe;

namespace Unity.Profiling
{
    /// <summary>
    ///     A counter for reporting a custom numerical performance metric to the
    ///     Unity Profiler.
    /// </summary>
    /// <remarks>
    ///     Use a `ProfilerCounter` to report a custom numerical performance metric
    ///     in your application to the Unity Profiler.
    ///
    ///     A `ProfilerCounter` can also be used in conjunction with a
    ///     [ProfilerRecorder](https://docs.unity3d.com/ScriptReference/Unity.Profiling.ProfilerRecorder.html)
    ///     to measure a custom numerical performance metric in a development
    ///     player, without the Unity Profiler attached. This is useful if you want
    ///     to visualize key performance metrics in your game during a test
    ///     play-through or if you have a continuous integration setup to track
    ///     performance.
    ///
    ///     A `ProfilerCounter` differs from a
    ///     <see cref="Unity.Profiling.ProfilerCounterValue{T}"/> in that it has
    ///     no internal storage for its value; the counter's value is passed
    ///     directly to the Profiler data stream when you call
    ///     <see cref="Unity.Profiling.ProfilerCounter{T}.Sample"/>. This is
    ///     useful if you don't require the counter to store its value, such as if
    ///     you are not accumulating its value over the frame, or are passing
    ///     already computed values stored elsewhere in memory.
    ///
    ///     To define a `ProfilerCounter`, you must provide a category, a
    ///     name, a data unit, and a type for the data that will be passed to the
    ///     Unity Profiler. For optimal performance, it's best practice to allocate
    ///     a `ProfilerCounter` once, such as by making it a static, readonly field.
    ///     ```
    ///     public static readonly ProfilerCounter&lt;int&gt; EnemyCount = new(
    ///         ProfilerCategory.Scripts,
    ///         "Enemy Count",
    ///         ProfilerMarkerDataUnit.Count);
    ///     ```
    ///
    ///     To report a `ProfilerCounter` value to the Unity Profiler, use its
    ///     <see cref="Unity.Profiling.ProfilerCounter{T}.Sample"/> method.
    ///     ```
    ///     Enemy[] m_Enemies;
    ///
    ///     void Update()
    ///     {
    ///         EnemyCount.Sample(m_Enemies.Length);
    ///     }
    ///     ```
    ///
    ///     A `ProfilerCounter` is reported to the Unity Profiler when its
    ///     <see cref="Unity.Profiling.ProfilerCounter{T}.Sample"/> method is
    ///     invoked. If you need to do computation on the counter's value, such as
    ///     accumulate it from multiple sources over a frame, then consider using
    ///     a <see cref="Unity.Profiling.ProfilerCounterValue{T}"/> instead.
    ///
    ///     A `ProfilerCounter` is compiled out in non-development builds.
    /// </remarks>
    /// <typeparam name="T">
    ///     The type of the counter's data. Can be `int`, `uint`, `long`, `ulong`,
    ///     `float`, or `double`.
    /// </typeparam>
#if ENABLE_PROFILER
    [StructLayout(LayoutKind.Sequential)]
#else
    [StructLayout(LayoutKind.Sequential, Size = 0)]
#endif
    public readonly struct ProfilerCounter<T> where T : unmanaged
    {
#if ENABLE_PROFILER
        [NativeDisableUnsafePtrRestriction]
        [NonSerialized]
        readonly IntPtr m_Ptr;

        [NonSerialized]
        readonly byte m_Type;
#endif

        /// <summary>
        ///     Creates a new `ProfilerCounter` with the provided category, name,
        ///     and data unit, which is reported to the Unity Profiler whenever
        ///     you call the `Sample` method.
        /// </summary>
        /// <param name="category">The category of the counter.</param>
        /// <param name="name">The name of the counter.</param>
        /// <param name="dataUnit">The data unit of the counter's value.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ProfilerCounter(ProfilerCategory category, string name, ProfilerMarkerDataUnit dataUnit)
        {
#if ENABLE_PROFILER
            m_Type = ProfilerUtility.GetProfilerMarkerDataType<T>();
            m_Ptr = ProfilerUnsafeUtility.CreateMarker(name, category, MarkerFlags.Counter, 1);
            ProfilerUnsafeUtility.SetMarkerMetadata(m_Ptr, 0, null, m_Type, (byte)dataUnit);
#endif
        }

        /// <summary>
        ///     Sample the counter with the provided value and send to the Unity
        ///     Profiler immediately.
        /// </summary>
        /// <remarks>
        ///     This method does nothing in non-development players.
        /// </remarks>
        /// <param name="value">
        ///     The value of the counter to send to the Unity Profiler.
        /// </param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        [Conditional("ENABLE_PROFILER")]
        [Pure]
        public void Sample(T value)
        {
#if ENABLE_PROFILER
            unsafe
            {
                var data = new ProfilerMarkerData
                {
                    Type = m_Type,
                    Size = (uint)UnsafeUtility.SizeOf<T>(),
                    Ptr = UnsafeUtility.AddressOf(ref value)
                };
                ProfilerUnsafeUtility.SingleSampleWithMetadata(m_Ptr, 1, &data);
            }
#endif
        }
    }
}
