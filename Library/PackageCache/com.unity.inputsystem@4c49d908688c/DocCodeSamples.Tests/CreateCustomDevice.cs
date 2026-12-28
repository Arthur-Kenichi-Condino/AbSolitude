// Samples for the "Create a custom device" tutorial (step-1-state-struct.md to
// step-6-device-commands-optional.md). Each step's version of MyDevice lives in its own
// namespace, so that every snippet compiles as it appears on its page.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace DocCodeSamples.Tests.CreateCustomDevice
{
    #region stateStruct
    // A "state struct" describes the memory format that a Device uses. Each Device can
    // receive and store memory in its custom format. InputControls then connect to
    // the individual pieces of memory and read out values from them.
    //
    // If it's important for the memory format to match 1:1 at the binary level
    // to an external representation, it's generally advisable to use
    // LayoutKind.Explicit.
    [StructLayout(LayoutKind.Explicit, Size = 32)]
    public struct MyDeviceState : IInputStateTypeInfo
    {
        // You must tag every state with a FourCC code for type
        // checking. The characters can be anything. Choose something that allows
        // you to easily recognize memory that belongs to your own Device.
        public FourCC format => new FourCC('M', 'Y', 'D', 'V');

        // InputControlAttributes on fields tell the Input System to create Controls
        // for the public fields found in the struct.

        // Assume a 16bit field of buttons. Create one button that is tied to
        // bit #3 (zero-based). Note that buttons don't need to be stored as bits.
        // They can also be stored as floats or shorts, for example. The
        // InputControlAttribute.format property determines which format the
        // data is stored in. If omitted, the system generally infers it from the value
        // type of the field.
        [InputControl(name = "button", layout = "Button", bit = 3)]
        [FieldOffset(0)]
        public ushort buttons;

        // Create a floating-point axis. If a name is not supplied, it is taken
        // from the field.
        [InputControl(layout = "Axis")]
        [FieldOffset(2)]
        public short axis;
    }
    #endregion
}

namespace DocCodeSamples.Tests.CreateCustomDevice.Step2
{
    #region deviceClass
    // InputControlLayoutAttribute attribute is only necessary if you want
    // to override the default behavior that occurs when you register your Device
    // as a layout.
    // The most common use of InputControlLayoutAttribute is to direct the system
    // to a custom "state struct" through the `stateType` property. See below for details.
    [InputControlLayout(displayName = "My Device", stateType = typeof(MyDeviceState))]
    public class MyDevice : InputDevice
    {
        // In the state struct, you added two Controls that you now want to
        // surface on the Device, for convenience. The Controls
        // get added to the Device either way. When you expose them as properties,
        // it is easier to get to the Controls in code.

        public ButtonControl button { get; private set; }
        public AxisControl axis { get; private set; }

        // The Input System calls this method after it constructs the Device,
        // but before it adds the device to the system. Do any last-minute setup
        // here.
        protected override void FinishSetup()
        {
            base.FinishSetup();

            // NOTE: The Input System creates the Controls automatically.
            //       This is why don't do `new` here but rather just look
            //       the Controls up.
            button = GetChildControl<ButtonControl>("button");
            axis = GetChildControl<AxisControl>("axis");
        }
    }
    #endregion

    internal class AddMyDevice
    {
        void Add()
        {
            #region addDevice
            InputSystem.AddDevice<MyDevice>();
            #endregion
        }
    }
}

namespace DocCodeSamples.Tests.CreateCustomDevice.Step3
{
    #region updateMethod
    public class MyDevice : InputDevice, IInputUpdateCallbackReceiver
    {
        //...

        public void OnUpdate()
        {
            // In practice, this would read out data from an external
            // API. This example uses some empty input.
            var state = new MyDeviceState();
            InputSystem.QueueStateEvent(this, state);
        }
    }
    #endregion
}

namespace DocCodeSamples.Tests.CreateCustomDevice.Step4
{
    #region registerOnStartup
    // Add the InitializeOnLoad attribute to automatically run the static
    // constructor of the class after each C# domain load.
#if UNITY_EDITOR
    [InitializeOnLoad]
#endif
    public class MyDevice : InputDevice, IInputUpdateCallbackReceiver
    {
        //...

        // From step 3.
        public void OnUpdate()
        {
            InputSystem.QueueStateEvent(this, new MyDeviceState());
        }

        static MyDevice()
        {
            // RegisterLayout() adds a "Control layout" to the system.
            // These can be layouts for individual Controls (like sticks)
            // or layouts for entire Devices (which are themselves
            // Controls) like in our case.
            InputSystem.RegisterLayout<MyDevice>();
        }

        // You still need a way to trigger execution of the static constructor
        // in the Player. To do this, you can add the RuntimeInitializeOnLoadMethod
        // to an empty method.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeInPlayer() {}
    }
    #endregion

    #region thirdPartyApi
    public static class ThirdPartyAPI
    {
        // This example assumes that the argument is a string that
        // contains the name of the Device, and that no two Devices
        // have the same name in the external API.
        public static Action<string> deviceAdded;
        public static Action<string> deviceRemoved;
    }
    #endregion

    #region deviceSupport
    // This example uses a MonoBehaviour with [ExecuteInEditMode]
    // on it to run the setup code. You can do this many other ways.
    [ExecuteInEditMode]
    public class MyDeviceSupport : MonoBehaviour
    {
        protected void OnEnable()
        {
            ThirdPartyAPI.deviceAdded += OnDeviceAdded;
            ThirdPartyAPI.deviceRemoved += OnDeviceRemoved;
        }

        protected void OnDisable()
        {
            ThirdPartyAPI.deviceAdded -= OnDeviceAdded;
            ThirdPartyAPI.deviceRemoved -= OnDeviceRemoved;
        }

        private void OnDeviceAdded(string name)
        {
            // Feed a description of the Device into the system. In response, the
            // system matches it to the layouts it has and creates a Device.
            InputSystem.AddDevice(
                new InputDeviceDescription
                {
                    interfaceName = "ThirdPartyAPI",
                    product = name
                });
        }

        private void OnDeviceRemoved(string name)
        {
            var device = InputSystem.devices.FirstOrDefault(
                x => x.description == new InputDeviceDescription
                {
                    interfaceName = "ThirdPartyAPI",
                    product = name,
                });

            if (device != null)
                InputSystem.RemoveDevice(device);
        }

        // Move the registration of MyDevice from the
        // static constructor to here, and change the
        // registration to also supply a matcher.
        protected void Awake()
        {
            // Add a match that catches any Input Device that reports its
            // interface as "ThirdPartyAPI".
            InputSystem.RegisterLayout<MyDevice>(
                matches: new InputDeviceMatcher()
                    .WithInterface("ThirdPartyAPI"));
        }
    }
    #endregion
}

namespace DocCodeSamples.Tests.CreateCustomDevice.Step4ExternalId
{
    public static class ThirdPartyAPI
    {
        public struct DeviceId {}
    }

    #region externalIdProperty
    public class MyDevice : InputDevice, IInputUpdateCallbackReceiver
    {
        //...

        // From step 3.
        public void OnUpdate()
        {
            InputSystem.QueueStateEvent(this, new MyDeviceState());
        }

        // This does NOT work correctly.
        public ThirdPartyAPI.DeviceId externalId { get; set; }
    }
    #endregion
}

namespace DocCodeSamples.Tests.CreateCustomDevice.Step5
{
    #region currentAndAll
    public class MyDevice : InputDevice, IInputUpdateCallbackReceiver
    {
        //...

        // From step 3.
        public void OnUpdate()
        {
            InputSystem.QueueStateEvent(this, new MyDeviceState());
        }

        public static MyDevice current { get; private set; }

        public static IReadOnlyList<MyDevice> all => s_AllMyDevices;
        private static List<MyDevice> s_AllMyDevices = new List<MyDevice>();

        public override void MakeCurrent()
        {
            base.MakeCurrent();
            current = this;
        }

        protected override void OnAdded()
        {
            base.OnAdded();
            s_AllMyDevices.Add(this);
        }

        protected override void OnRemoved()
        {
            base.OnRemoved();
            s_AllMyDevices.Remove(this);
        }
    }
    #endregion
}

namespace DocCodeSamples.Tests.CreateCustomDevice.Step6
{
    #region deviceCommands
    public class MyDevice : InputDevice, IInputUpdateCallbackReceiver
    {
        //...

        // From step 3.
        public void OnUpdate()
        {
            InputSystem.QueueStateEvent(this, new MyDeviceState());
        }

        protected override unsafe long ExecuteCommand(InputDeviceCommand* commandPtr)
        {
            var type = commandPtr->type;
            if (type == RequestSyncCommand.Type)
            {
                // Report that the device supports the sync command and has handled it.
                // This will prevent device reset during focus changes.
                return InputDeviceCommand.GenericSuccess;
            }

            if (type == QueryCanRunInBackground.Type)
            {
                // Notify that the device supports running in the background.
                ((QueryCanRunInBackground*)commandPtr)->canRunInBackground = true;
                return InputDeviceCommand.GenericSuccess;
            }

            // Report that the device doesn't support any other command.
            return InputDeviceCommand.GenericFailure;
        }
    }
    #endregion
}
