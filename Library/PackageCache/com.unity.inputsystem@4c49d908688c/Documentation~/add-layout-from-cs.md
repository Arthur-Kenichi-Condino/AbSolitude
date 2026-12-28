---
uid: input-system-add-layout-from-cs
---

# Add a layout from C#

In its most basic form, a layout can be expressed by a C# class derived from:

* [`InputControl`](xref:UnityEngine.InputSystem.InputControl) for a Control layout.
* [`InputDevice`](xref:UnityEngine.InputSystem.InputDevice) for a Device layout.

[!code-cs[deviceClass](../DocCodeSamples.Tests/AddLayoutFromCs.cs#deviceClass)]

You can then register the layout with [`InputSystem.RegisterLayout`](xref:UnityEngine.InputSystem.InputSystem). This works the same for Control and for Device layouts.

[!code-cs[registerLayout](../DocCodeSamples.Tests/AddLayoutFromCs.cs#registerLayout)]

When the layout is instantiated, the system looks at every field and property defined directly in the type to potentially turn it into one or more [Control items](control-items.md).

1. If the field or property is annotated with [`InputControlAttribute`](xref:UnityEngine.InputSystem.Layouts.InputControlAttribute), the system applies the attribute's properties to the Control item. Some special defaults apply in this case:
    * If no [`offset`](xref:UnityEngine.InputSystem.Layouts.InputControlAttribute) is set, and the attribute is applied to a field, [`offset`](xref:UnityEngine.InputSystem.Layouts.InputControlAttribute) defaults to the offset of the field.
    * If no [`name`](xref:UnityEngine.InputSystem.Layouts.InputControlAttribute) is set, it defaults to the name of the property/field.
    * If no [`layout`](xref:UnityEngine.InputSystem.Layouts.InputControlAttribute) is set, the system infers it from the type of the field/property.
2. If the field or property has a struct type which implements [`IInputStateTypeInfo`](xref:UnityEngine.InputSystem.LowLevel.IInputStateTypeInfo), the field is considered to be an embedded [state struct](#using-a-state-structure) and the system recurses into the field or property to gather Controls from it.
3. Otherwise, if the type of the field or property is based on [`InputControl`](xref:UnityEngine.InputSystem.InputControl), the system adds a [Control item](control-items.md) similar to case 1, where the member is annotated with [`InputControlAttribute`](xref:UnityEngine.InputSystem.Layouts.InputControlAttribute).

## Using a state structure

When you implement support for a new Input Device, there's usually an existing data format in which the Input System receives input for the Device. The easiest way to add support for the data format is to describe it with a C# struct annotated with [`InputControlAttribute`](xref:UnityEngine.InputSystem.Layouts.InputControlAttribute).

[!code-cs[stateStruct](../DocCodeSamples.Tests/AddLayoutFromCs.cs#stateStruct)]
