#if !UNITY_DISABLE_MANAGED_COMPONENTS
using UnityEngine;

namespace Unity.Entities
{
    static class BakerCompanionExtensions
    {
        internal static void AddCompanion<T>(this IBaker baker, Entity entity, T authoring) where T : Component
        {
            baker.AddComponent(entity, new CompanionComponent<T> { CompanionRef = authoring });
        }
    }
}
#endif
