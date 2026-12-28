---
uid: input-system-bindings-from-code
---

# Bindings in code

Add, change, and erase bindings, set their parameters, and override them at runtime from your scripts.

Everything you can do with bindings in the **Input Actions Editor** window, you can also do with the [`InputBinding`](xref:UnityEngine.InputSystem.InputBinding) API. For information about creating the actions themselves in code, refer to [Create actions in code](create-actions-in-code.md).

| **Topic** | **Description** |
| :--- | :--- |
| [Add, change, and erase bindings in code](add-change-erase-bindings-code.md) | Add bindings to actions, change and erase them, assign them to control schemes, and look up the properties of a binding. |
| [Add composite bindings in code](add-composite-bindings-code.md) | Add composite bindings, bind each part to one or more controls, and set the composite's parameters. |
| [Create custom composite bindings](create-custom-composite-binding.md) | Define your own composite type in a script, register it, and give it a custom editor UI. |
| [Set binding parameters in code](set-binding-parameters-code.md) | Get and override the parameters of the processors, interactions, and composites on your bindings. |
| [Apply binding overrides in code](apply-binding-overrides-code.md) | Change a binding's path, processors, or interactions at runtime without changing the binding itself. |

## Additional resources

- [Introduction to bindings](introduction-to-bindings.md)
- [Composite bindings](composite-bindings.md)
- [Control paths](control-paths.md)
- [Binding resolution](binding-resolution.md)
