---
uid: input-system-override-layout-definitions
---

# Override layout definitions

You can non-destructively change aspects of an existing layout using layout overrides. You can call [`InputSystem.RegisterLayoutOverride`](xref:UnityEngine.InputSystem.InputSystem) to register a layout as an override of its [base layout](layout-inheritance.md). The system then adds any property present in the override to the base layout or to existing properties.

[!code-cs[registerLayoutOverride](../DocCodeSamples.Tests/OverrideLayoutDefinitions.cs#registerLayoutOverride)]
