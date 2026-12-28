---
uid: input-system-input-from-code
---

# Input configuration in code

Create, load, and configure actions and bindings in scripts instead of in the **Input Actions Editor** window.

You can set up [actions](Actions.md), [bindings](introduction-to-bindings.md), and related settings in the **Input Actions Editor** window or in code. Use the pages in this section when you want full control in your scripts, need to generate or load definitions at runtime, or don't want to use an [input action asset](action-assets.md).

| **Topic** | **Description** |
| :--- | :--- |
| [Declare standalone actions](declare-standalone-actions.md) | Expose `InputAction` and `InputActionMap` fields on a `MonoBehaviour` and configure them in the **Inspector** window or in code. |
| [Configure input from JSON](configure-input-from-json.md) | Create or load `InputActionMap` and `InputActionAsset` instances from JSON strings at edit time or runtime. |
| [Create actions in code](create-actions-in-code.md) | Create and configure actions entirely in code. |
| [Bindings in code](configure-bindings-from-code.md) | Work with `InputBinding` in code: add, change, or erase bindings, and set up composites, parameters, overrides, and control schemes. |

For a high-level map of the actions API (enabling, polling, callbacks), refer to [Scripting with actions API overview](api-overview.md).

## Additional resources

- [Setting up input](setting-up-input.md)
- [Control paths](control-paths.md)
- [Actions](Actions.md)
- [Add processors to bindings and actions](add-processors-bindings-actions.md)
- [Introduction to bindings](introduction-to-bindings.md)
- [Apply interactions to bindings in code](apply-interactions-bindings.md#apply-interactions-to-bindings-in-code)
- [Apply interactions to actions in code](apply-interactions-actions.md#apply-interactions-to-actions-in-code)
