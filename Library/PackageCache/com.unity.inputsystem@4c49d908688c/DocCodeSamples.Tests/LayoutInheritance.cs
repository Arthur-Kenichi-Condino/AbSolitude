namespace DocCodeSamples.Tests
{
    using UnityEngine.InputSystem;
    using UnityEngine.InputSystem.Layouts;

    #region deriveClass
    // MyDerivedGamepad has all the controls of the Gamepad layout.
    [InputControlLayout(displayName = "My Derived Gamepad")]
    internal class MyDerivedGamepad : Gamepad
    {
    }
    #endregion

    internal class LayoutInheritance
    {
        void RegisterDerivedClass()
        {
            #region registerClass
            InputSystem.RegisterLayout<MyDerivedGamepad>();
            #endregion
        }

        void RegisterDerivedJson()
        {
            var myGamepadJson = System.IO.File.ReadAllText(
                "Packages/com.unity.inputsystem/DocCodeSamples.Tests/MyGamepadDeadzoneLayout.json");

            #region registerJson
            InputSystem.RegisterLayout(myGamepadJson);
            #endregion
        }

        void RegisterDerivedWithBuilder()
        {
            #region deriveWithBuilder
            InputSystem.RegisterLayoutBuilder(() =>
            {
                var builder = new InputControlLayout.Builder()
                    .WithName("MyBuiltGamepad")
                    .Extend("Gamepad");

                // Replace the deadzone settings of the left stick from the Gamepad layout.
                builder.AddControl("leftStick")
                    .WithProcessors("stickDeadzone(min=0.125,max=0.925)");

                return builder.Build();
            }, "MyBuiltGamepad", baseLayout: "Gamepad");

            // Create a device from the derived layout.
            InputSystem.AddDevice("MyBuiltGamepad");
            #endregion
        }
    }
}
