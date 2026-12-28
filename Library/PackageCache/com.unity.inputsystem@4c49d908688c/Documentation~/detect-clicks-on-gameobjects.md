---
uid: input-system-detect-clicks-on-gameobjects
---

# Detect clicks and touches on GameObjects

Find out which GameObject the user clicks or touches, by casting a ray from the camera through the pointer position.

The Input System reports where the pointer is, but it doesn't know about the GameObjects in your scene. To find the GameObject under the pointer when the user presses, cast a ray from the camera through the pointer position. This approach works for mouse, pen, and touch input, because [`Pointer.current`](xref:UnityEngine.InputSystem.Pointer) is whichever of these devices the user used most recently.

## Prerequisites

Before you start, make sure that your scene meets the following requirements:

* The GameObjects that you want to detect have a [Collider](https://docs.unity3d.com/Manual/collider-types-introduction.html) component. The example on this page uses 3D physics. For 2D GameObjects, use [`Physics2D`](https://docs.unity3d.com/ScriptReference/Physics2D.html) instead.
* The scene has a camera tagged **MainCamera**, because the example uses [`Camera.main`](https://docs.unity3d.com/ScriptReference/Camera-main.html).

## Detect the GameObject under the pointer

To log the name of the GameObject that the user clicks or touches:

1. Create a C# script with the following code, and add it to a GameObject in your scene:

    [!code-cs[detectClicks](../DocCodeSamples.Tests/DetectClicksOnGameObjects.cs)]

2. Enter Play mode, then click or touch a GameObject that has a Collider.

    The **Console** window shows the name of the GameObject.

On a touchscreen, `Pointer.current` follows only the primary touch, which is the first finger the user puts down. While that finger stays down, the example ignores other fingers. To detect the GameObject under each finger, read every touch as described in [Read all touches](touch-polling.md#read-all-touches), and cast a ray from each touch position.

## Detect clicks in other ways

Depending on your project, you can also use the following approaches:

* In Unity 6.4 and later, [`MonoBehaviour.OnMouseDown`](https://docs.unity3d.com/ScriptReference/MonoBehaviour.OnMouseDown.html) and the other `OnMouse` events work with the Input System.
* To use the Unity UI (uGUI) event system, add a **Physics Raycaster** component to your camera, and implement `IPointerClickHandler` in a script on the GameObject. Your scene also needs an **EventSystem** with an [Input System UI Input Module](introduction-ui-input-module.md).

## Additional resources

* [Pointer devices introduction](pointers-introduction.md)
* [Query and control mouse devices in code](query-mouse-devices.md)
* [Common input tasks](HowDoI.md)
