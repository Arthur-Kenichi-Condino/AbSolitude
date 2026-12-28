---
uid: components-managed
---

# Managed components

> [!NOTE]
> Managed components are deprecated. In Unity 6.7, the APIs that access managed component data cause compilation errors. Use [unmanaged components](components-unmanaged.md) instead, and reference `UnityEngine.Object` instances with [`UnityObjectRef<T>`](reference-unity-objects.md) fields.

A managed component is a class that implements the `IComponentData` interface. A struct that implements `IComponentData` can't contain managed (reference-type) fields. A shared component is always a struct, and it's a managed shared component if it contains managed fields, such as `string` or other classes.

In Unity 6.7, the APIs that read or write managed component data are obsolete, and code that uses them causes a compilation error. These APIs include the `EntityManager.GetComponentObject`, `EntityManager.GetSharedComponentManaged`, and `Baker.AddComponentObject` methods and the `SystemAPI.ManagedAPI` class. For the list of errors, refer to [Managed component APIs cause compilation errors](upgrade-guide.md#managed-component-apis-cause-compilation-errors).

To fix these errors, convert your managed components to unmanaged components. For more information, refer to [Convert managed components to unmanaged components](upgrade-guide.md#convert-managed-components-to-unmanaged-components).

## Additional resources

* [Unmanaged components overview](components-unmanaged.md)
* [Reference Unity objects in your code](reference-unity-objects.md)
