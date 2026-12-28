using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Unity.Collections;
using Unity.Entities.Conversion;
using Unity.Mathematics;
using Unity.Profiling;
using UnityEngine;

namespace Unity.Entities
{
#if !UNITY_DISABLE_MANAGED_COMPONENTS
    [DisableAutoCreation]
    internal partial class BakingCompanionComponentSystem : SystemBase
    {
        EntityQuery                             m_CompanionComponentsQuery;
        EntityQuery                             m_RemoveCompanionComponentsQuery;
        HashSet<ComponentType>                  m_CompanionTypeSet = new HashSet<ComponentType>();
        HashSet<TypeIndex>                      m_CompanionWrapperTypeIndices = new HashSet<TypeIndex>();
        Dictionary<TypeIndex, TypeIndex>        m_WrapperToRawTypeIndex = new Dictionary<TypeIndex, TypeIndex>();
        // Per raw hybrid type: query matching companion entities that lost this specific
        // CompanionComponent<T> wrapper. Used to strip the raw T slot when one companion sub-type
        // goes away while others on the same entity remain (e.g. removing a collider from a Volume).
        List<(ComponentType RawType, EntityQuery Query)> m_PerTypeRemoveQueries = new();
        bool                                    m_CompanionQueryDirty = true;
        internal static string                  k_CreateCompanionGameObjectsMarkerName = "Create Companion GameObjects";
        ProfilerMarker                          m_CreateCompanionGameObjectsMarker = new ProfilerMarker(k_CreateCompanionGameObjectsMarkerName);
        List<ComponentType>                     m_ComponentTypesOrderedByDependency = new();
        Dictionary<ComponentType, int>          m_ComponentTypeToDependencyOrder = new();
        Dictionary<Type, TypeIndex>             m_CompanionComponentTypeIndexByType = new();

        TypeIndex GetCompanionComponentTypeIndex(Type unityComponentType)
        {
            if (!m_CompanionComponentTypeIndexByType.TryGetValue(unityComponentType, out var typeIndex))
            {
                var closedType = typeof(CompanionComponent<>).MakeGenericType(unityComponentType);
                typeIndex = TypeManager.GetTypeIndex(closedType);
                m_CompanionComponentTypeIndexByType[unityComponentType] = typeIndex;
            }
            return typeIndex;
        }

        void OrderByDependency(List<UnityEngine.Component> components)
        {
            void AddType(System.Type type)
            {
                if (m_ComponentTypeToDependencyOrder.ContainsKey(type)) return;

                List<System.Type> requiredTypes = new();

                foreach (var require in type.GetCustomAttributes<UnityEngine.RequireComponent>(true))
                {
                    void AddIfNotNull(System.Type type)
                    {
                        if (type != null)
                        {
                            requiredTypes.Add(type);
                            AddType(type);
                        }
                    }

                    AddIfNotNull(require.m_Type0);
                    AddIfNotNull(require.m_Type1);
                    AddIfNotNull(require.m_Type2);
                }

                int insertIndex = 0;
                foreach (var required in requiredTypes)
                {
                    insertIndex = math.max(insertIndex, m_ComponentTypeToDependencyOrder[required] + 1);
                }

                m_ComponentTypesOrderedByDependency.Insert(insertIndex, type);

                for (int i = insertIndex; i < m_ComponentTypesOrderedByDependency.Count; i++)
                {
                    m_ComponentTypeToDependencyOrder[m_ComponentTypesOrderedByDependency[i]] = i;
                }
            }

            foreach (var component in components)
            {
                var type = component.GetType();
                AddType(type);
            }

            // NOTE : the inversion of A and B is intentional, the components should be removed in reverse order.
            components.Sort((a, b) => m_ComponentTypeToDependencyOrder[b.GetType()].CompareTo(m_ComponentTypeToDependencyOrder[a.GetType()]));
        }

        unsafe void CreateCompanionGameObjects()
        {
            using (m_CreateCompanionGameObjectsMarker.Auto())
            {
                var bakingSystem = World.GetExistingSystemManaged<BakingSystem>();

                UpdateCompanionQuery();

                // Clean up Companion Components dangling after a potential companion was removed.
                // Two-level strip: per-companion-type for raw hybrid slots (fires when one companion
                // sub-type is dropped while others on the same entity remain), then the full strip
                // for CompanionLink / LinkTransform / ActiveCleanup on entities that lost every
                // companion wrapper. Both are exclusively BakingSystem-owned, so the baker's revert
                // can't clean them up on our behalf.
                // RemoveComponent against entities that don't have the type is a cheap no-op.
                foreach (var (rawType, perTypeQuery) in m_PerTypeRemoveQueries)
                    EntityManager.RemoveComponent(perTypeQuery, rawType);
                EntityManager.RemoveComponent<CompanionLinkTransform>(m_RemoveCompanionComponentsQuery);
                EntityManager.RemoveComponent<CompanionGameObjectActiveCleanup>(m_RemoveCompanionComponentsQuery);
                EntityManager.RemoveComponent<CompanionLink>(m_RemoveCompanionComponentsQuery);

                var archetypeChunkArray = m_CompanionComponentsQuery.ToArchetypeChunkArray(Allocator.Temp);

                Archetype* prevArchetype = null;
                var companionSlotOffset = -1;
                var companionSlotSizeOf = -1;
                var unityObjectTypes = new NativeList<TypeIndex>(10, Allocator.Temp);

                foreach(var archetypeChunk in archetypeChunkArray)
                {
                    var archetype = archetypeChunk.Archetype.Archetype;

                    if (prevArchetype != archetype)
                    {
                        companionSlotOffset = -1;
                        companionSlotSizeOf = -1;
                        unityObjectTypes.Clear();

                        for (int i = 0; i < archetype->TypesCount; i++)
                        {
                            var slotTypeIndex = archetype->Types[i].TypeIndex;
                            if (m_CompanionWrapperTypeIndices.Contains(slotTypeIndex))
                            {
                                if (companionSlotOffset == -1)
                                {
                                    companionSlotOffset = archetype->Offsets[i];
                                    companionSlotSizeOf = archetype->SizeOfs[i];
                                }

                                unityObjectTypes.Add(m_WrapperToRawTypeIndex[slotTypeIndex]);
                            }
                        }

                        if (companionSlotOffset == -1)
                            throw new System.InvalidOperationException("CompanionComponent Query produced Archetype without a CompanionComponent<T>");
                    }

                    var chunk = archetypeChunk.m_Chunk;
                    var count = chunk.Count;
                    var entities = (Entity*)chunk.Buffer;

                    for (int entityIndex = 0; entityIndex < count; entityIndex++)
                    {
                        var entity = entities[entityIndex];

                        var authoringEntityId = *(EntityId*)(chunk.Buffer + (companionSlotOffset + companionSlotSizeOf * entityIndex));
                        var obj = (UnityEngine.Component)Resources.EntityIdToObject(authoringEntityId);
                        // The first time this code is called the sourceGameObject is the authoring GameObject.
                        // In further calls, this points to the previous companionGameObject
                        var sourceGameObject = obj.gameObject;

                        try
                        {
                            UnityEngine.SceneManagement.Scene companionScene;
#if UNITY_EDITOR
                            // We only move into the companion scene if we're currently doing live conversion.
                            // Otherwise this is handled by de-serialisation.
                            if (bakingSystem.IsLiveConversion())
                            {
                                companionScene = CompanionGameObjectUtility.GetCompanionScene(true);
                            }
                            else
#endif
                            {
                                companionScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                            }

                            // Replicate the authoringGameObject, we then strip Components we don't care about
                            var companionGameObject = UnityEngine.Object.Instantiate(sourceGameObject, companionScene) as GameObject;
                            companionGameObject.SetActive(false);

                            #if UNITY_EDITOR
                            CompanionGameObjectUtility.SetCompanionFlags(companionGameObject);
                            CompanionGameObjectUtility.SetCompanionName(entity, companionGameObject);
                            #endif

                            var components = companionGameObject.GetComponents<UnityEngine.Component>();
                            var unwantedComponentsList = new List<UnityEngine.Component>();
                            foreach (var component in components)
                            {
                                // This is possible if a MonoBehaviour is added but the Script cannot be found
                                // We can remove this if we disallow custom Hybrid Components
                                if (component == null)
                                    continue;

                                var type = component.GetType();
                                if (type == typeof(UnityEngine.Transform))
                                    continue;

                                var typeIndex = TypeManager.GetTypeIndex(type);
                                bool foundType = false;
                                for (int i = 0; i < unityObjectTypes.Length; i++)
                                {
                                    if (unityObjectTypes[i] == typeIndex)
                                    {
                                        foundType = true;
                                        break;
                                    }
                                }

                                if (foundType)
                                {
                                    var hybridComponent = companionGameObject.GetComponent(type);

                                    // The baker wrote this CompanionComponent<type> with the authoring component's
                                    // EntityId; now the companion GameObject exists, so repoint it at that instance.
                                    var companionComponentTypeIndex = GetCompanionComponentTypeIndex(type);
                                    EntityManager.AddComponent(entity, ComponentType.FromTypeIndex(companionComponentTypeIndex));
                                    var access = EntityManager.GetCheckedEntityDataAccess();
                                    var ptr = (EntityId*)access->GetComponentDataRawRW(entity, companionComponentTypeIndex);
                                    *ptr = hybridComponent.GetEntityId();
                                }
                                else
                                {
                                    unwantedComponentsList.Add(component);
                                }
                            }

                            // Deletion of unwanted components is deferred so they can be ordered and removed
                            // without violating the dependency constraints of [RequireComponent].
                            OrderByDependency(unwantedComponentsList);
                            foreach (var unwanted in unwantedComponentsList)
                            {
                                UnityEngine.Object.DestroyImmediate(unwanted);
                            }

                            // Delete old object if it exists
                            if (EntityManager.HasComponent<CompanionLink>(entity))
                            {
                                var link = EntityManager.GetComponentData<CompanionLink>(entity);
                                CompanionLink.DestroyObject(link.Companion.Id.entityId);
                            }

                            if (EntityManager.HasComponent<CompanionGameObjectActiveCleanup>(entity))
                                EntityManager.RemoveComponent<CompanionGameObjectActiveCleanup>(entity);

                            var newEntityId = companionGameObject.GetEntityId();
                            EntityManager.AddComponentData(entity, new CompanionLink { Companion = UnityObjectRef<GameObject>.FromInstanceID(newEntityId) });
                            EntityManager.AddComponentData(entity, new CompanionLinkTransform { CompanionTransform = companionGameObject.transform });

                            // Can't detach children before instantiate because that won't work with a prefab
                            for (int child = companionGameObject.transform.childCount - 1; child >= 0; child -= 1)
                                UnityEngine.Object.DestroyImmediate(companionGameObject.transform.GetChild(child).gameObject);
                        }
                        catch (System.Exception exception)
                        {
                            Debug.LogException(exception, sourceGameObject);
                        }
                    }
                }

                archetypeChunkArray.Dispose();
                unityObjectTypes.Dispose();
            }
        }

        protected override void OnUpdate()
        {
            CreateCompanionGameObjects();
        }

        private void UpdateCompanionQuery()
        {
            if (!m_CompanionQueryDirty)
                return;

            foreach (var type in CompanionComponentSupportedTypes.Types)
            {
                m_CompanionTypeSet.Add(type);
            }

#if UNITY_EDITOR
            if (BakingUtility.AdditionalCompanionComponentTypes.Count > 0)
            {
                foreach (var additionalType in BakingUtility.AdditionalCompanionComponentTypes)
                    m_CompanionTypeSet.Add(additionalType);
            }
#endif

            // Derive the closed CompanionComponent<T> wrapper type indices. Bakers write the wrapper,
            // and this system's query matches only on wrappers whose raw T is on the internal allow-list.
            m_CompanionWrapperTypeIndices.Clear();
            m_WrapperToRawTypeIndex.Clear();
            m_PerTypeRemoveQueries.Clear();
            var wrapperTypes = new ComponentType[m_CompanionTypeSet.Count];
            int idx = 0;
            foreach (var rawType in m_CompanionTypeSet)
            {
                var wrapperTypeIndex = GetCompanionComponentTypeIndex(rawType.GetManagedType());
                var wrapperType = ComponentType.FromTypeIndex(wrapperTypeIndex);
                m_CompanionWrapperTypeIndices.Add(wrapperTypeIndex);
                m_WrapperToRawTypeIndex[wrapperTypeIndex] = rawType.TypeIndex;
                wrapperTypes[idx++] = wrapperType;

                // Query for companion entities that lost this specific wrapper; used to strip the
                // raw T slot independently of whether other companion sub-types on the same entity
                // stay put. Order-version filter restricts enumeration to chunks that had structural
                // changes since the last bake — the only place a wrapper add/revert could have
                // shifted an entity into a new archetype worth re-checking.
                var perTypeQuery = EntityManager.CreateEntityQuery(new EntityQueryDesc
                {
                    All = new ComponentType[] { typeof(CompanionLink) },
                    None = new ComponentType[] { wrapperType },
                    Options = EntityQueryOptions.IncludeDisabledEntities | EntityQueryOptions.IncludePrefab
                });
                perTypeQuery.SetOrderVersionFilter();
                m_PerTypeRemoveQueries.Add((rawType, perTypeQuery));
            }

            var entityQueryDesc = new EntityQueryDesc
            {
                Any = wrapperTypes,
                All = new ComponentType[] {typeof(BakedEntity)},
                Options = EntityQueryOptions.IncludeDisabledEntities | EntityQueryOptions.IncludePrefab
            };
            m_CompanionComponentsQuery = EntityManager.CreateEntityQuery(entityQueryDesc);
            m_CompanionComponentsQuery.SetOrderVersionFilter();

            m_RemoveCompanionComponentsQuery = EntityManager.CreateEntityQuery(new EntityQueryDesc
            {
                All = new ComponentType[] {typeof(CompanionLink)},
                None = wrapperTypes,
                Options = EntityQueryOptions.IncludeDisabledEntities | EntityQueryOptions.IncludePrefab
            });

            m_CompanionQueryDirty = false;
        }
    }
#endif
}
