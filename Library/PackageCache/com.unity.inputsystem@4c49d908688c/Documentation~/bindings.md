---
uid: input-system-bindings-landing
---

# Bindings

Create and edit the bindings that connect actions to controls, and understand how the Input System resolves them.

A binding connects an [action](Actions.md) to one or more [controls](controls.md), identified by a [control path](control-paths.md). Bindings are either simple or composite. You add and edit them in the **Input Actions Editor** window or in code, and the Input System resolves them to the devices connected at runtime.

| **Topic** | **Description** |
| :--- | :--- |
| [Introduction to bindings](introduction-to-bindings.md) | Understand how bindings connect actions to controls, and the difference between simple and composite bindings. |
| [Composite bindings](composite-bindings.md) | Combine several controls into one value, and choose from the available composite types. |
| [Composite types reference](composite-types-reference.md) | Find the parts and parameters of each composite type. |
| [Add, duplicate, or delete a binding](add-duplicate-delete-binding.md) | Add, duplicate, or delete bindings in the **Input Actions Editor** window. |
| [Select a control for a binding](select-control-binding.md) | Choose the specific control that a binding is bound to, such as a specific button or stick on a gamepad, or a specific keyboard key. |
| [Edit composite bindings](edit-composite-bindings.md) | Assign controls to a composite's parts and change its type. |
| [Group bindings to control schemes](group-binding-to-control-scheme.md) | Group related bindings by device type, so that you can enable or disable groups of bindings. |
| [Binding resolution](binding-resolution.md) | Understand how the Input System resolves binding configurations to the connected input devices. |
| [Restrict binding resolution to a specific device](restrict-binding-resolution-to-device.md) | Specify which devices a binding resolves to. |
| [Binding conflicts](binding-conflicts.md) | Understand how the Input System resolves conflicting or ambiguous situations, such as when multiple bindings map to the same action. |
| [Initial state checks](binding-initial-state-checks.md) | Understand how the Input System handles a control that's already pressed when an action is enabled, and how to change this behavior. |

## Additional resources

- [Actions](Actions.md)
- [Control paths](control-paths.md)
- [Control schemes](control-schemes.md)
- [User rebinding at runtime](user-rebinding-runtime.md)
