namespace DocCodeSamples.Tests
{
    using UnityEngine.UIElements;

    internal class UnderstandUiCompatibility
    {
        void RegisterClickOnly(Button button)
        {
            #region clickEventOnly
            button.RegisterCallback<ClickEvent>(_ => ButtonWasClicked());
            #endregion
        }

        void RegisterClicked(Button button)
        {
            #region clickedAction
            button.clicked += () => ButtonWasClicked();
            #endregion
        }

        void ButtonWasClicked() {}
    }
}
