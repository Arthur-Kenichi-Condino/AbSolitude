#if !UNITY_DISABLE_MANAGED_COMPONENTS
using UnityEngine;
using UnityObject = UnityEngine.Object;

namespace Unity.Entities
{
    struct CompanionLinkTransform : IComponentData
    {
        public UnityObjectRef<Transform> CompanionTransform;
    }

    struct CompanionLink : IComponentData
    {
        public UnityObjectRef<GameObject> Companion;

        public static void DestroyObject(EntityId entityId)
        {
            var unityObject = Resources.EntityIdToObject(entityId);
            if (unityObject == null)
                return;
#if UNITY_EDITOR
            if (Application.isPlaying)
                UnityObject.Destroy(unityObject);
            else
                UnityObject.DestroyImmediate(unityObject);
#else
            UnityObject.Destroy(unityObject);
#endif
        }
    }
}

#endif
