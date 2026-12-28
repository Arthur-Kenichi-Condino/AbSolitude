namespace DocCodeSamples.Tests.DeviceMatching
{
    using UnityEngine.InputSystem;
    using UnityEngine.InputSystem.Layouts;

    public class MyDevice : InputDevice
    {
    }

    internal class DeviceMatchingExamples
    {
        void RegisterMatchers()
        {
            #region registerMatchers
            // Register a new layout and supply a matcher for it.
            InputSystem.RegisterLayout<MyDevice>(
                matches: new InputDeviceMatcher()
                    .WithInterface("HID")
                    .WithProduct("MyDevice.*")
                    .WithManufacturer("MyBrand"));

            // Register an alternate matcher for an already registered layout.
            InputSystem.RegisterLayoutMatcher<MyDevice>(
                new InputDeviceMatcher()
                    .WithInterface("HID")
                    .WithProduct("MyOtherDevice.*")
                    .WithManufacturer("MyBrand"));
            #endregion
        }
    }
}
