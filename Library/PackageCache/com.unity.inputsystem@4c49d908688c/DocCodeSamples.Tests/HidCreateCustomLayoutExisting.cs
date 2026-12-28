namespace DocCodeSamples.Tests
{
    using UnityEngine.InputSystem;

    internal class HidCreateCustomLayoutExisting
    {
        void Example()
        {
            var myDeviceJson = System.IO.File.ReadAllText(
                "Packages/com.unity.inputsystem/DocCodeSamples.Tests/MyDeviceLayout.json");

            #region registerAndCreate
            InputSystem.RegisterLayout(myDeviceJson);
            var device = InputSystem.AddDevice("MyDevice");
            #endregion
        }
    }
}
