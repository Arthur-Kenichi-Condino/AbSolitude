using System;
using System.Diagnostics;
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
    ///     Use a `ProfilerCounterValue` to report a custom numerical performance
    ///     metric to the Unity Profiler.
    ///
    ///     A `ProfilerCounterValue` can also be used in conjunction with a
    ///     [ProfilerRecorder](https://docs.unity3d.com/ScriptReference/Unity.Profiling.ProfilerRecorder.html)
    ///     to measure a custom numerical performance metric in a development
    ///     player, without the Unity Profiler attached. This is useful if you want
    ///     to visualize key performance metrics in your game during a test
    ///     play-through or if you have a continuous integration setup to track
    ///     performance.
    ///
    ///     A `ProfilerCounterValue` differs from a
    ///     <see cref="Unity.Profiling.ProfilerCounter{T}"/> in that it holds a
    ///     small amount of memory for the value in the counter itself. This is
    ///     useful if you need to accumulate its value from multiple sources over
    ///     a frame.
    ///
    ///     To define a `ProfilerCounterValue`, you must provide a name and a type
    ///     for the underlying data. For optimal performance, it's best practice
    ///     to allocate a `ProfilerCounterValue` once, such as by making it a
    ///     static, readonly field.
    ///     ```
    ///     public static readonly ProfilerCounterValue&lt;int&gt; BulletCount = new("Bullet Count");
    ///     ```
    ///
    ///     To set or change a `ProfilerCounterValue`'s value, you can use its
    ///     <see cref="Unity.Profiling.ProfilerCounterValue{T}.Value"/> property.
    ///     ```
    ///     void Awake()
    ///     {
    ///         BulletCount.Value += 1;
    ///     }
    ///     void OnDestroy()
    ///     {
    ///         BulletCount.Value -= 1;
    ///     }
    ///     ```
    ///
    ///     By default, the current
    ///     <see cref="Unity.Profiling.ProfilerCounterValue{T}.Value"/> of a
    ///     `ProfilerCounterValue` will be reported automatically to the Unity
    ///     Profiler at the end of each frame. This is useful when you need to
    ///     report a performance metric every frame, including if you need to
    ///     accumulate a performance metric from multiple sources over a frame
    ///     and report it once, such as from multiple instances of a MonoBehaviour.
    ///
    ///     To change the reporting behavior, pass a
    ///     [ProfilerCounterOptions](https://docs.unity3d.com/ScriptReference/Unity.Profiling.ProfilerCounterOptions.html)
    ///     instance to the appropriate constructors without the
    ///     `ProfilerCounterOptions.FlushOnEndOfFrame` bit set. If a
    ///     `ProfilerCounterValue` is explicitly configured not to report its
    ///     value to the Profiler each frame, its value can be reported manually
    ///     by calling its <see cref="Unity.Profiling.ProfilerCounterValue{T}.Sample"/>
    ///     method. This is useful if you have a performance metric that you wish to
    ///     report at a cadence other than the frame rate.
    ///
    ///     A `ProfilerCounterValue` is compiled out in non-development builds.
    /// </remarks>
    /// <typeparam name="T">
    ///     The type of the counter's underlying data. Can be `int`, `uint`,
    ///     `long`, `ulong`, `float`, or `double`.
    /// </typeparam>
#if ENABLE_PROFILER
    [StructLayout(LayoutKind.Sequential)]
#else
    [StructLayout(LayoutKind.Sequential, Size = 1)]
#endif
    public readonly struct ProfilerCounterValue<T> where T : unmanaged
    {
#if ENABLE_PROFILER
        [NativeDisableUnsafePtrRestriction]
        [NonSerialized]
        readonly unsafe T* m_Value;
#endif

        /// <summary>
        ///     Creates a new `ProfilerCounterValue` with the provided name,
        ///     which belongs to the `ProfilerCategory.Scripts` category and is
        ///     reported to the Unity Profiler at the end of the CPU frame.
        /// </summary>
        /// <param name="name">The name of the counter.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ProfilerCounterValue(string name)
        {
#if ENABLE_PROFILER
            byte dataType = ProfilerUtility.GetProfilerMarkerDataType<T>();
            unsafe
            {
                m_Value = (T*)ProfilerUnsafeUtility.CreateCounterValue(out var counterPtr, name, ProfilerUnsafeUtility.CategoryScripts, MarkerFlags.Default, dataType, (byte)ProfilerMarkerDataUnit.Undefined, UnsafeUtility.SizeOf<T>(), ProfilerCounterOptions.FlushOnEndOfFrame);
            }
#endif
        }

        /// <summary>
        ///     Creates a new `ProfilerCounterValue` with the provided name
        ///     and data unit, which belongs to the `ProfilerCategory.Scripts`
        ///     category and is reported to the Unity Profiler at the end of
        ///     the CPU frame.
        /// </summary>
        /// <param name="name">The name of the counter.</param>
        /// <param name="dataUnit">The data unit of the counter's value.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ProfilerCounterValue(string name, ProfilerMarkerDataUnit dataUnit)
        {
#if ENABLE_PROFILER
            byte dataType = ProfilerUtility.GetProfilerMarkerDataType<T>();
            unsafe
            {
                m_Value = (T*)ProfilerUnsafeUtility.CreateCounterValue(out var counterPtr, name, ProfilerUnsafeUtility.CategoryScripts, MarkerFlags.Default, dataType, (byte)dataUnit, UnsafeUtility.SizeOf<T>(), ProfilerCounterOptions.FlushOnEndOfFrame);
            }
#endif
        }

        /// <summary>
        ///     Creates a new `ProfilerCounterValue` with the provided name,
        ///     data unit, and options, which belongs to the
        ///     `ProfilerCategory.Scripts` category.
        /// </summary>
        /// <param name="name">The name of the counter.</param>
        /// <param name="dataUnit">The data unit of the counter's value.</param>
        /// <param name="counterOptions">
        ///     The options specifying how to configure the counter.
        /// </param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ProfilerCounterValue(string name, ProfilerMarkerDataUnit dataUnit, ProfilerCounterOptions counterOptions)
        {
#if ENABLE_PROFILER
            byte dataType = ProfilerUtility.GetProfilerMarkerDataType<T>();
            unsafe
            {
                m_Value = (T*)ProfilerUnsafeUtility.CreateCounterValue(out var counterPtr, name, ProfilerUnsafeUtility.CategoryScripts, MarkerFlags.Default, dataType, (byte)dataUnit, UnsafeUtility.SizeOf<T>(), counterOptions);
            }
#endif
        }

        /// <summary>
        ///     Creates a new `ProfilerCounterValue` with the provided
        ///     category, name, and data unit, which is reported to the
        ///     Unity Profiler at the end of the CPU frame.
        /// </summary>
        /// <param name="category">The category of the counter.</param>
        /// <param name="name">The name of the counter.</param>
        /// <param name="dataUnit">The data unit of the counter's value.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ProfilerCounterValue(ProfilerCategory category, string name, ProfilerMarkerDataUnit dataUnit)
        {
#if ENABLE_PROFILER
            byte dataType = ProfilerUtility.GetProfilerMarkerDataType<T>();
            unsafe
            {
                m_Value = (T*)ProfilerUnsafeUtility.CreateCounterValue(out var counterPtr, name, category, MarkerFlags.Default, dataType, (byte)dataUnit, UnsafeUtility.SizeOf<T>(), ProfilerCounterOptions.FlushOnEndOfFrame);
            }
#endif
        }

        /// <summary>
        ///     Creates a new `ProfilerCounterValue` with the provided
        ///     category, name, data unit, and options.
        /// </summary>
        /// <param name="category">The category of the counter.</param>
        /// <param name="name">The name of the counter.</param>
        /// <param name="dataUnit">The data unit of the counter's value.</param>
        /// <param name="counterOptions">
        ///     The options specifying how to configure the counter.
        /// </param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ProfilerCounterValue(ProfilerCategory category, string name, ProfilerMarkerDataUnit dataUnit, ProfilerCounterOptions counterOptions)
        {
#if ENABLE_PROFILER
            byte dataType = ProfilerUtility.GetProfilerMarkerDataType<T>();
            unsafe
            {
                m_Value = (T*)ProfilerUnsafeUtility.CreateCounterValue(out var counterPtr, name, category, MarkerFlags.Default, dataType, (byte)dataUnit, UnsafeUtility.SizeOf<T>(), counterOptions);
            }
#endif
        }

        /// <summary>
        ///     The current value of the counter.
        /// </summary>
        /// <remarks>
        ///     In non-development players this property is not implemented
        ///     and returns zero.
        /// </remarks>
        public T Value
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
#if ENABLE_PROFILER
                unsafe
                {
                    return *m_Value;
                }
#else
                return default;
#endif
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
#if ENABLE_PROFILER
                unsafe
                {
                    *m_Value = value;
                }
#endif
            }
        }

        /// <summary>
        ///     Sends the counter's current value to the Unity Profiler
        ///     immediately.
        /// </summary>
        /// <remarks>
        ///     Use this method to report the counter's current value to
        ///     the Unity Profiler. It is only necessary to use this
        ///     method if the counter has been explicitly configured to
        ///     not automatically report its value each frame when it
        ///     was created.
        ///
        ///     This method does nothing in non-development players.
        /// </remarks>
        [Conditional("ENABLE_PROFILER")]
        public void Sample()
        {
#if ENABLE_PROFILER
            unsafe
            {
                ProfilerUnsafeUtility.FlushCounterValue(m_Value);
            }
#endif
        }
    }
}
