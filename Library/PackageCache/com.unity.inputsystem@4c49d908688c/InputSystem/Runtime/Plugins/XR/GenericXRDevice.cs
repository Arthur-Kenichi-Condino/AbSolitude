using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR.Haptics;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.XR;

namespace UnityEngine.InputSystem.XR
{
    /// <summary>
    /// The base type for all XR head-mounted displays (HMDs).
    /// </summary>
    ///
    /// <remarks>
    /// To give head tracking an extra update before rendering, first enable `beforeRender` updates in your device layout, as shown in the example.
    ///
    /// Then queue extra `StateEvent` instances for your HMD just before rendering. If your HMD combines non-tracking and tracking controls, you can update only the tracking controls by sending a delta event instead of a full state event.
    /// </remarks>
    /// <example>
    /// <code>
    /// {
    ///     "name" : "MyHMD",
    ///     "extend" : "HMD",
    ///     "beforeRender" : "Update"
    /// }
    /// </code>
    /// </example>
    [InputControlLayout(isGenericTypeOfDevice = true, displayName = "XR HMD", canRunInBackground = true)]
    public class XRHMD : TrackedDevice
    {
        /// <summary>
        /// Accessor for left eye position.
        /// </summary>
        [InputControl(noisy = true)]
        public Vector3Control leftEyePosition { get; protected set; }

        /// <summary>
        /// Accessor for left eye rotation.
        /// </summary>
        [InputControl(noisy = true)]
        public QuaternionControl leftEyeRotation { get; protected set; }

        /// <summary>
        /// Accessor for right eye position.
        /// </summary>
        [InputControl(noisy = true)]
        public Vector3Control rightEyePosition { get; protected set; }

        /// <summary>
        /// Accessor for right eye rotation.
        /// </summary>
        [InputControl(noisy = true)]
        public QuaternionControl rightEyeRotation { get; protected set; }

        /// <summary>
        /// Accessor for center eye position.
        /// </summary>
        [InputControl(noisy = true)]
        public Vector3Control centerEyePosition { get; protected set; }

        /// <summary>
        /// Accessor for center eye rotation.
        /// </summary>
        [InputControl(noisy = true)]
        public QuaternionControl centerEyeRotation { get; protected set; }

        /// <summary>
        /// Override for FinishSetup().
        /// </summary>
        protected override void FinishSetup()
        {
            base.FinishSetup();

            centerEyePosition = GetChildControl<Vector3Control>("centerEyePosition");
            centerEyeRotation = GetChildControl<QuaternionControl>("centerEyeRotation");
            leftEyePosition = GetChildControl<Vector3Control>("leftEyePosition");
            leftEyeRotation = GetChildControl<QuaternionControl>("leftEyeRotation");
            rightEyePosition = GetChildControl<Vector3Control>("rightEyePosition");
            rightEyeRotation = GetChildControl<QuaternionControl>("rightEyeRotation");
        }
    }

    /// <summary>
    /// The base type for all XR handed controllers.
    /// </summary>
    [InputControlLayout(commonUsages = new[] { "LeftHand", "RightHand" }, isGenericTypeOfDevice = true, displayName = "XR Controller")]
    public class XRController : TrackedDevice
    {
        /// <summary>
        /// The active left-hand `XRController`, or `null` if none is connected.
        /// </summary>
        /// <remarks>
        /// This property matches any tracked device that has the `LeftHand` device usage.
        /// </remarks>
        /// <example>
        /// <para>To set up an action that targets the left-hand XR controller, use a binding path with the `{leftHand}` usage:</para>
        /// <code>
        /// var action = new InputAction(binding: "&lt;XRController&gt;{leftHand}/position");
        /// </code>
        /// <para>To make the left-hand XR controller behave like the right-hand one, change its usage:</para>
        /// <code>
        /// var controller = XRController.leftHand;
        /// InputSystem.SetDeviceUsage(controller, CommonUsages.RightHand);
        /// </code>
        /// </example>
        public static XRController leftHand => InputSystem.GetDevice<XRController>(CommonUsages.LeftHand);

        /// <summary>
        /// The active right-hand `XRController`, or `null` if none is connected.
        /// </summary>
        /// <remarks>This property matches any tracked device that has the `RightHand` device usage.</remarks>
        public static XRController rightHand => InputSystem.GetDevice<XRController>(CommonUsages.RightHand);

        /// <summary>
        /// Override for FinishSetup().
        /// </summary>
        protected override void FinishSetup()
        {
            base.FinishSetup();
#if UNITY_INPUT_SYSTEM_ENABLE_XR && (ENABLE_VR || UNITY_GAMECORE)
            var capabilities = description.capabilities;
            var deviceDescriptor = XRDeviceDescriptor.FromJson(capabilities);

            if (deviceDescriptor != null)
            {
                if ((deviceDescriptor.characteristics & InputDeviceCharacteristics.Left) != 0)
                    InputSystem.SetDeviceUsage(this, CommonUsages.LeftHand);
                else if ((deviceDescriptor.characteristics & InputDeviceCharacteristics.Right) != 0)
                    InputSystem.SetDeviceUsage(this, CommonUsages.RightHand);
            }
#endif
        }
    }

    /// <summary>
    /// Identifies a controller that is capable of rumble or haptics.
    /// </summary>
    public class XRControllerWithRumble : XRController
    {
        /// <summary>
        /// Sends an impulse command with the given amplitude and duration.
        /// </summary>
        /// <param name="amplitude"> Amplitude of the impulse.</param>
        /// <param name="duration"> Duration of the impulse.</param>
        public void SendImpulse(float amplitude, float duration)
        {
            var command = SendHapticImpulseCommand.Create(0, amplitude, duration);
            ExecuteCommand(ref command);
        }
    }
}
