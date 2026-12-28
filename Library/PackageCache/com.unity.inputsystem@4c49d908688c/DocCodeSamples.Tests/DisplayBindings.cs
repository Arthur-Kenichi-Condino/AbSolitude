#if UNITY_INPUT_SYSTEM_ENABLE_UI
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DocCodeSamples.Tests
{
    internal class DisplayBindings
    {
        void DisplayBindingAsText(InputAction action, Button rebindButton)
        {
            #region displayAsText
            // Get a binding string for the action as a whole. This takes into account which
            // bindings are currently active and the actual controls bound to the action.
            rebindButton.GetComponentInChildren<Text>().text = action.GetBindingDisplayString();

            // Get a binding string for a specific binding on an action by index.
            rebindButton.GetComponentInChildren<Text>().text = action.GetBindingDisplayString(1);

            // Look up binding indices with GetBindingIndex.
            var bindingIndex = action.GetBindingIndex(InputBinding.MaskByGroup("Gamepad"));
            rebindButton.GetComponentInChildren<Text>().text =
                action.GetBindingDisplayString(bindingIndex);
            #endregion
        }

        void DisplayBindingAsIcon(InputAction action, Text label, Image iconImage, Sprite aButtonIcon, Sprite dpadUpIcon)
        {
            #region displayAsIcon
            // Call GetBindingDisplayString() such that it also returns information about the
            // name of the device layout and path of the control on the device.
            // The first argument is the index of the binding within InputAction.bindings.
            var bindingString = action.GetBindingDisplayString(0, out var deviceLayout, out var controlPath);

            // If it's a gamepad, look up an icon for the control.
            Sprite icon = null;
            if (!string.IsNullOrEmpty(deviceLayout)
                && !string.IsNullOrEmpty(controlPath)
                && InputSystem.IsFirstLayoutBasedOnSecond(deviceLayout, "Gamepad"))
            {
                switch (controlPath)
                {
                    case "buttonSouth": icon = aButtonIcon; break;
                    case "dpad/up": icon = dpadUpIcon; break;
                    // Add cases for the other controls.
                }
            }

            // If you have an icon, display it instead of the text.
            if (icon != null)
            {
                // Display icon.
                label.gameObject.SetActive(false);
                iconImage.gameObject.SetActive(true);
                iconImage.sprite = icon;
            }
            else
            {
                // Display text.
                label.gameObject.SetActive(true);
                iconImage.gameObject.SetActive(false);
                label.text = bindingString;
            }
            #endregion
        }
    }
}
#endif
