---
uid: input-system-read-input-editor-windows
description: Read device input, such as pen pressure and mouse position, in custom Editor windows, Inspectors, and property drawers.
---

# Read input in custom Editor windows

Read device input, such as pen pressure and mouse position, in custom Editor windows, Inspectors, and property drawers.

Use the Input System in Editor code to build tools that respond to device input, such as a painting tool that uses pen pressure. You can read input in [`EditorWindow`](https://docs.unity3d.com/ScriptReference/EditorWindow.html) code, and in any other code that Unity calls from [`OnGUI()`](https://docs.unity3d.com/ScriptReference/EditorWindow.OnGUI.html) methods, such as property drawers and Inspectors.

In Editor code, read device controls directly. Actions don't respond to input in Editor window code.

## Read pen input in an Editor window

To read the pen position and pressure in a custom Editor window:

1. In your project, create a C# script in a folder named `Editor`.
1. In the script, create a class that derives from `EditorWindow`.
1. In the class's `OnGUI()` method, use `Pen.current` to get the current pen, and use `ReadValue()` to read its `position` and `pressure` controls.
1. Add a way to open the window, for example a menu item that calls `EditorWindow.GetWindow`.

The following example shows an Editor window that reads the pen position and pressure:

[!code-cs[penInEditorWindow](../DocCodeSamples.Tests/ReadInputEditorWindows.cs#penInEditorWindow)]

After you open the window, its `OnGUI()` method reads the current position and pressure of the pen each time Unity draws the window. To read other devices, use the same approach with their controls, for example `Mouse.current.position.ReadValue()`.

## Use pointer coordinates in Editor code

`EditorWindow` code and the application screen, which the [`Screen`](https://docs.unity3d.com/ScriptReference/Screen.html) class describes, use different coordinate systems. `EditorWindow` code has its origin in the upper-left corner, with Y down. The application screen has its origin in the bottom-left corner, with Y up.

The Input System converts pointer coordinates automatically, based on where you read them. For example, `Mouse.current.position.ReadValue()` returns Editor UI coordinates (Y down) when you call it from `EditorWindow` code, and application screen coordinates (Y up) when you call it anywhere else. You don't need to convert the coordinates yourself.

Internally, the Editor-only `AutoWindowSpace` processor performs this conversion. The Input System applies it to the `position` control of pointer devices, such as a mouse, pen, or touchscreen.

## Additional resources

- [Pen devices](devices-pen.md)
- [Mouse devices](devices-mouse.md)
- [Introduction to processors](introduction-to-processors.md)
- [Editor Windows](https://docs.unity3d.com/Manual/editor-EditorWindows.html)
