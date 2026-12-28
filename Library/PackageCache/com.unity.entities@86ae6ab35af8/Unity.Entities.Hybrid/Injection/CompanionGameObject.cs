#if !UNITY_DISABLE_MANAGED_COMPONENTS
using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

namespace Unity.Entities
{
#if UNITY_EDITOR
    [InitializeOnLoad] // ensures type manager is initialized on domain reload when not playing
#endif
    static unsafe class AttachToEntityClonerInjection
    {
        static readonly Dictionary<TypeIndex, Type> s_RawTypeByCompanionWrapperTypeIndex = new();

        // Given a closed CompanionComponent<T> wrapper type index, return its T (the UnityEngine.Component type).
        static Type GetRawCompanionType(TypeIndex wrapperTypeIndex)
        {
            if (!s_RawTypeByCompanionWrapperTypeIndex.TryGetValue(wrapperTypeIndex, out var rawType))
            {
                rawType = TypeManager.GetType(wrapperTypeIndex).GetGenericArguments()[0];
                s_RawTypeByCompanionWrapperTypeIndex[wrapperTypeIndex] = rawType;
            }
            return rawType;
        }

        // Injection is used to keep everything GameObject related outside of Unity.Entities

        static AttachToEntityClonerInjection()
        {
            Initialize();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Initialize()
        {
            TypeManager.Initialize();
            ManagedComponentStore.CompanionLinkTypeIndex = TypeManager.GetTypeIndex(typeof(CompanionLink));
            ManagedComponentStore.CompanionLinkTransformTypeIndex = TypeManager.GetTypeIndex(typeof(CompanionLinkTransform));
            ManagedComponentStore.RepointCompanionComponents = RepointCompanionComponentsDelegate;
            ManagedComponentStore.AssignCompanionComponentsToCompanionGameObjects = AssignCompanionComponentsToCompanionGameObjectsDelegate;
            ManagedComponentStore.DestroyCompanionGameObjects = DestroyCompanionGameObjectsDelegate;
        }

        static void DestroyCompanionGameObjectsDelegate(EntityId* companionLinkIds, int count)
        {
            for (int i = 0; i < count; i++)
                CompanionLink.DestroyObject(companionLinkIds[i]);
        }

        /// <summary>
        /// Repoints the cloned entities' <see cref="CompanionComponent{T}"/> wrappers at the freshly instantiated
        /// companion GameObjects during batched Instantiate. The wrappers were chunk-copied and still hold
        /// the source entity's component EntityIds, so each one is redirected to the matching component on
        /// the clone's own companion GameObject.
        /// </summary>
        /// <param name="dstEntities">The instantiated entities. One per <paramref name="instanceCount"/>.</param>
        /// <param name="dstComponentLinkIds">The cloned companion GameObject EntityIds. One per <paramref name="instanceCount"/>.</param>
        /// <param name="instanceCount">Number of instances created.</param>
        /// <param name="entityComponentStore">The store that owns the instantiated entities.</param>
        static void RepointCompanionComponentsDelegate(Entity* dstEntities, EntityId* dstComponentLinkIds, int instanceCount, EntityComponentStore* entityComponentStore)
        {
            var globalSystemVersion = entityComponentStore->GlobalSystemVersion;

            for (int i = 0; i < instanceCount; ++i)
            {
                var companionGameObject = (GameObject)Resources.EntityIdToObject(dstComponentLinkIds[i]);
                #if UNITY_EDITOR
                CompanionGameObjectUtility.SetCompanionName(dstEntities[i], companionGameObject);
                #endif

                var archetype = entityComponentStore->GetArchetype(dstEntities[i]);
                RepointCompanionWrappers(dstEntities[i], companionGameObject, archetype, entityComponentStore, globalSystemVersion);
            }
        }

        static void AssignCompanionComponentsToCompanionGameObjectsDelegate(EntityManager entityManager, NativeArray<Entity> entities)
        {
            var store = entityManager.GetCheckedEntityDataAccess()->EntityComponentStore;
            var globalSystemVersion = store->GlobalSystemVersion;

            for (int i = 0; i < entities.Length; ++i)
            {
                var entity = entities[i];
                var companionGameObject = entityManager.GetComponentData<CompanionLink>(entity).Companion.Value;

                var archetype = entityManager.GetChunk(entity).Archetype.Archetype;
                RepointCompanionWrappers(entity, companionGameObject, archetype, store, globalSystemVersion);
            }

            entityManager.RemoveComponent<CompanionGameObjectActiveCleanup>(entities);
        }

        // Repoints every companion wrapper on the entity at the matching component of its companion
        // GameObject. The wrappers were chunk-copied during clone/deserialize and still hold the source
        // entity's component EntityIds, so each one is redirected to the component on this entity's own
        // companion GameObject.
        static void RepointCompanionWrappers(Entity entity, GameObject companionGameObject, Archetype* archetype,
            EntityComponentStore* store, uint globalSystemVersion)
        {
            var types = archetype->Types;
            // Wrappers are non-zero-sized unmanaged components, so they only live in the native range.
            for (int t = 1; t < archetype->NativeComponentsEnd; ++t)
            {
                var typeIndex = types[t].TypeIndex;
                if (!CompanionComponentTypeIndices.Contains(typeIndex))
                    continue;

                var component = companionGameObject.GetComponent(GetRawCompanionType(typeIndex));
                var ptr = (EntityId*)store->GetComponentDataWithTypeRW(entity, typeIndex, globalSystemVersion);
                *ptr = component.GetEntityId();
            }
        }
    }
}
#endif
