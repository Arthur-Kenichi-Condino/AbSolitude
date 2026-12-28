namespace DocCodeSamples.Tests
{
    using UnityEngine.InputSystem;

    internal class OverrideLayoutDefinitions
    {
        void RegisterOverride()
        {
            #region registerLayoutOverride
            // Add an extra Control to the "Mouse" layout
            const string json = @"
                {
                    ""name"" : ""Overrides"",
                    ""extend"" : ""Mouse"",
                    ""controls"" : [
                        { ""name"" : ""extraControl"", ""layout"" : ""Button"" }
                    ]
                }
            ";

            InputSystem.RegisterLayoutOverride(json);
            #endregion
        }
    }
}
