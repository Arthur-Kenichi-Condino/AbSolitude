---
uid: input-system-screen-custom-control
---

# Create a custom on-screen control

Derive a class from the on-screen control base class to report input from your own UI elements as a device control.

The built-in [**On-Screen Button** and **On-Screen Stick**](introduction-on-screen-controls.md) components cover buttons and sticks. For other UI elements, such as a slider or a dial, derive your own class from [`OnScreenControl`](xref:UnityEngine.InputSystem.OnScreen.OnScreenControl). Your class sends values to the control in its control path, as if they came from a device.

## Create the control class

To create a custom on-screen control class:

1. Create a MonoBehaviour script, and change its base class to `OnScreenControl`.
1. To receive presses and releases on the UI element, implement the `IPointerDownHandler` and `IPointerUpHandler` interfaces from the `UnityEngine.EventSystems` namespace.
1. Add a serialized `string` field for the control path, and override the `controlPathInternal` property to return it. `OnScreenControl` reads this property to find the control to send values to.
1. To limit the **Control Path** picker in the **Inspector** window to one type of control, add the `[InputControl]` attribute to the field. For example, `[InputControl(layout = "Button")]`.
1. In your event handlers, call [`SendValueToControl`](xref:UnityEngine.InputSystem.OnScreen.OnScreenControl.SendValueToControl*) to send a value to the control.

The following example recreates the built-in **On-Screen Button** with the minimum code. When the user presses the UI element, the button reports a value of 1, and when the user releases it, the button reports 0:

[!code-cs[customOnScreenButton](../DocCodeSamples.Tests/CreateCustomOnScreenControl.cs#customOnScreenButton)]

## Use the custom control

To use the custom control in your scene:

1. From the main menu, select **GameObject** > **UI** > **Image**. Unity adds a **Canvas** and an **EventSystem** if the scene doesn't have them.
1. Add your custom component to the GameObject.
1. In the **Inspector** window, set **Control Path** to the control that the on-screen control reports as input, such as **Button South [Gamepad]**.
1. Make sure the **EventSystem** has an [Input System UI Input Module](introduction-ui-input-module.md).

Any action bound to the control in **Control Path** now responds when the user presses the UI element.

## Additional resources

- [Introduction to on-screen controls](introduction-on-screen-controls.md)
- [Create an on-screen button control](create-on-screen-button-control.md)
- [Create an on-screen stick control](create-on-screen-stick-control.md)
