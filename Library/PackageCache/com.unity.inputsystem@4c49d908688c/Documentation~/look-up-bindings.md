---
uid: input-system-look-up-bindings
---

# Look up bindings

You can retrieve the bindings of an action using its [`InputAction.bindings`](xref:UnityEngine.InputSystem.InputAction) property which returns a read-only array of [`InputBinding`](xref:UnityEngine.InputSystem.InputBinding) structs.

[!code-cs[actionBindings](../DocCodeSamples.Tests/LookUpBindings.cs#actionBindings)]

Also, all the bindings for all actions in an [`InputActionMap`](xref:UnityEngine.InputSystem.InputActionMap) are made available through the [`InputActionMap.bindings`](xref:UnityEngine.InputSystem.InputActionMap) property. The bindings are associated with actions through an [action ID](xref:UnityEngine.InputSystem.InputAction) or [action name](xref:UnityEngine.InputSystem.InputAction) stored in the [`InputBinding.action`](xref:UnityEngine.InputSystem.InputBinding) property.

[!code-cs[actionMapBindings](../DocCodeSamples.Tests/LookUpBindings.cs#actionMapBindings)]

You can also look up the indices of specific bindings in [`InputAction.bindings`](xref:UnityEngine.InputSystem.InputAction) using the [`InputActionRebindingExtensions.GetBindingIndex`](xref:UnityEngine.InputSystem.InputActionRebindingExtensions) method.

[!code-cs[bindingIndices](../DocCodeSamples.Tests/LookUpBindings.cs#bindingIndices)]

Finally, you can look up the binding that corresponds to a specific control through [`GetBindingIndexForControl`](xref:UnityEngine.InputSystem.InputActionRebindingExtensions). This way, you can, for example, map a control found in the [`controls`](xref:UnityEngine.InputSystem.InputAction) array of an [`InputAction`](xref:UnityEngine.InputSystem.InputAction) back to an [`InputBinding`](xref:UnityEngine.InputSystem.InputBinding).

[!code-cs[bindingForControl](../DocCodeSamples.Tests/LookUpBindings.cs#bindingForControl)]
