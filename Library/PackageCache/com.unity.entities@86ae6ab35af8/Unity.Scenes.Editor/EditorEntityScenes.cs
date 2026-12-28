using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Burst.CompilerServices;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Core.Compression;
using Unity.Entities;
using Unity.Entities.Content;
using Unity.Entities.Baking;
using Unity.Entities.Serialization;
using Unity.Entities.Streaming;
using Unity.Mathematics;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Hash128 = Unity.Entities.Hash128;
using UnityObject = UnityEngine.Object;
using AssetImportContext = UnityEditor.AssetImporters.AssetImportContext;
using BinaryWriter = Unity.Entities.Serialization.BinaryWriter;

namespace Unity.Scenes.Editor
{
    internal struct WriteEntitySceneSettings
    {
#pragma warning disable CS0649 // Field is never assigned to, and will always have its default value
        public string OutputPath;
        public Codec Codec;
        public Entity PrefabRoot;
#pragma warning restore CS0649 // Field is never assigned to, and will always have its default value
        public bool SerializeComponentTypeNames;
    }

    /// <summary>
    /// Provides utility methods for dealing with entity sub scenes in the editor.
    /// </summary>
    public static class EditorEntityScenes
    {
        static readonly ProfilerMarker k_ProfileEntitiesSceneSave = new ProfilerMarker("EntitiesScene.Save");
        static readonly ProfilerMarker k_ProfileEntitiesSceneSaveHeader = new ProfilerMarker("EntitiesScene.WriteHeader");
        static readonly ProfilerMarker k_ProfileEntitiesSceneWriteObjRefs = new ProfilerMarker("EntitiesScene.WriteObjectReferences");

#region Baking
        static void RegisterDependencies(AssetImportContext importContext, UnsafeList<BakeDependencies.AssetState> assetDependencies)
        {
            for (int i = 0; i < assetDependencies.Length; i++)
            {
                var guid = assetDependencies[i].GUID;
                if (GUIDHelper.IsBuiltin(in guid))
                {
                    // AssetImportContext does not support dependencies on inbuilt assets
                    continue;
                }
                if (guid.Empty())
                    continue;
                importContext.DependsOnArtifact(guid);
            }
        }

        internal static SceneSectionData[] BakeAndWriteEntityScene(Scene scene, BakingSettings settings, List<ReferencedUnityObjects> sectionRefObjs, WriteEntitySceneSettings writeEntitySettings)
        {
            using var world = new World("EditorScenesBakingWorld");

            bool disposeBlobAssetCache = false;
            if (!settings.BlobAssetStore.IsCreated)
            {
                settings.BlobAssetStore = new BlobAssetStore(128);
                disposeBlobAssetCache = true;
            }

            BakingUtility.BakeScene(world, scene, settings, false, null);

            var bakingSystem = world.GetExistingSystemManaged<BakingSystem>();

            if (settings.PrefabRoot != null)
                writeEntitySettings.PrefabRoot = bakingSystem.GetEntity(settings.PrefabRoot);

            // The importer needs to depend on all asset artifacts
            if (settings.AssetImportContext != null)
                RegisterDependencies(settings.AssetImportContext, bakingSystem.GetAllAssetDependencies());

            // Optimizing and writing the scene is done here to include potential log messages in the conversion log.
            EntitySceneOptimization.Optimize(world);

            var sections = WriteEntitySceneInternalBaking(world.EntityManager, settings.SceneGUID, scene.name, settings.AssetImportContext, sectionRefObjs, writeEntitySettings);

            if (disposeBlobAssetCache)
                settings.BlobAssetStore.Dispose();

            return sections;
        }

        internal static void RemoveBakingOnlyTypes(EntityManager entityManager)
        {
            // Removing EntityGUID as well as Baking Types
            var entityGUIDTypeIndex = TypeManager.GetTypeIndex(typeof(EntityGuid));
            var allTempBakingTypes = TypeManager.AllTypes.Where(t => (t.BakingOnlyType || t.TypeIndex == entityGUIDTypeIndex)).ToArray();
            for (int i = 0; i < allTempBakingTypes.Length; i++)
            {
                var componentType = ComponentType.FromTypeIndex(allTempBakingTypes[i].TypeIndex);
                EntityQueryDesc desc = new EntityQueryDesc()
                {
                    All = new [] {componentType},
                    Options = EntityQueryOptions.IncludeDisabledEntities | EntityQueryOptions.IncludePrefab
                };
                using (var query = entityManager.CreateEntityQuery(desc))
                {
                    entityManager.RemoveComponent(query, componentType);
                }
            }
        }

        internal static SceneSectionData[] WriteEntitySceneInternalBaking(EntityManager entityManager, Hash128 sceneGUID,
            string sceneName, AssetImportContext importContext, List<ReferencedUnityObjects> sectionRefObjs, WriteEntitySceneSettings writeEntitySceneSettings)
        {
            RemoveBakingOnlyTypes(entityManager);

            using (var allTypes = new NativeParallelHashMap<ComponentType, int>(100, Allocator.Temp))
            using (var archetypes = new NativeList<EntityArchetype>(Allocator.Temp))
            {
                entityManager.GetAllArchetypes(archetypes);
                for (int i = 0; i < archetypes.Length; i++)
                {
                    var archetype = archetypes[i];
                    unsafe
                    {
                        if (archetype.Archetype->EntityCount == 0)
                            continue;
                    }

                    using (var componentTypes = archetype.GetComponentTypes())
                        foreach (var componentType in componentTypes)
                            if (allTypes.TryAdd(componentType, 0))
                            {
                                if(importContext != null)
                                    TypeDependencyCache.AddComponentTypeDependency(importContext, componentType);
                            }
                }

                using (var types = allTypes.GetKeyArray(Allocator.Temp))
                {
                    // Stable iteration order required for reproducible artifact hashes
                    var sortedTypeInfos = new TypeManager.TypeInfo[types.Length];
                    for (int i = 0; i < types.Length; i++)
                        sortedTypeInfos[i] = TypeManager.GetTypeInfo(types[i].TypeIndex);
                    Array.Sort(sortedTypeInfos, (a, b) => a.StableTypeHash.CompareTo(b.StableTypeHash));
                    WriteExportedTypes(importContext, writeEntitySceneSettings, sceneGUID, sortedTypeInfos);
                }
            }
            return WriteEntitySceneInternal(entityManager, sceneGUID, sceneName, importContext, sectionRefObjs, writeEntitySceneSettings);
        }

        internal static void WriteExportedTypes(AssetImportContext ctx, WriteEntitySceneSettings writeEntitySceneSettings, Hash128 sceneGUID, IEnumerable<TypeManager.TypeInfo> typeInfos)
        {
            if (typeInfos.Any())
            {
                if (ctx != null)
                {
                    using (var memoryStream = new MemoryStream())
                    {
                        using (var writer = new StreamWriter(memoryStream))
                        {
                            WriteExportedTypesWithWriter(writer, typeInfos);
                        }

                        string ext = GetExportedTypesExtension(EntityScenesPaths.PathType.EntitiesExportedTypes);
                        ctx.SetOutputArtifactData(ext, memoryStream.ToArray());
                    }
                }
                else
                {
                    string exportedTypesPath = GetExportedTypesPath(EntityScenesPaths.PathType.EntitiesExportedTypes, sceneGUID.ToString(), writeEntitySceneSettings.OutputPath);

                using (var writer = File.CreateText(exportedTypesPath))
                    {
                        WriteExportedTypesWithWriter(writer, typeInfos);
                    }
                }
            }
        }

        internal static void WriteExportedTypesWithWriter(StreamWriter writer, IEnumerable<TypeManager.TypeInfo> typeInfos)
        {
            writer.WriteLine($"::Exported Types (by stable hash)::");
            foreach (var typeInfo in typeInfos)
            {
                // Record exported types in a separate log file for debug purposes
                writer.WriteLine($"0x{typeInfo.StableTypeHash:x16} - {typeInfo.StableTypeHash,22} - {typeInfo.Type.FullName}");
            }
        }

        internal static string GetExportedTypesPath(EntityScenesPaths.PathType type, string sceneGUID, string outputPath)
        {
            return Path.Combine(outputPath, sceneGUID + "." + EntityScenesPaths.GetExtension(type));
        }

        internal static string GetExportedTypesExtension(EntityScenesPaths.PathType type)
        {
            return "." + EntityScenesPaths.GetExtension(type);
        }

#endregion
        /// <summary> Obsolete. Use <see cref="Scene.isSubScene"/> instead.</summary>
        [Obsolete("IsEntitySubScene is deprecated, use Scene.isSubScene (RemovedAfter 2021-04-27)")]
        internal static bool IsEntitySubScene(Scene scene)
        {
            return scene.isSubScene;
        }

        static unsafe MinMaxAABB GetBoundsAndRemove(EntityManager entityManager, EntityQuery query)
        {
            var bounds = MinMaxAABB.Empty;
            using (var allBounds = query.ToComponentDataArray<SceneBoundingVolume>(Allocator.TempJob))
            {
                foreach (var b in allBounds)
                    bounds.Encapsulate(b.Value);
            }

            // query requires SceneBoundingVolume and SceneSection; entities that only have these types should be
            // destroyed at this point.
            var emptyEntityArchetype =
                entityManager.CreateArchetype(typeof(SceneBoundingVolume), typeof(SceneSection));
            var pEmptyArchetype = emptyEntityArchetype.Archetype;
            var ecs = entityManager.GetCheckedEntityDataAccess()->EntityComponentStore;
            using (var entities = query.ToEntityArray(Allocator.TempJob))
            {
                foreach (var e in entities)
                {
                    var chunk = ecs->GetChunk(e);
                    var chunkArchetype = ecs->GetArchetype(chunk);
                    if (chunkArchetype == pEmptyArchetype)
                    {
                        entityManager.DestroyEntity(e);
                    }
                    else
                        entityManager.RemoveComponent<SceneBoundingVolume>(e);
                }
            }

            return bounds;
        }

        internal static string GetSceneWritePathExtension(EntityScenesPaths.PathType type, string subsectionName)
        {
            var prefix = string.IsNullOrEmpty(subsectionName) ? "" : subsectionName + ".";
            return prefix + EntityScenesPaths.GetExtension(type);
        }

        internal static string GetSceneWritePath(EntityScenesPaths.PathType type, string subsectionName, Hash128 sceneGUID, string outputPath)
        {
            var prefix = string.IsNullOrEmpty(subsectionName) ? "" : subsectionName + ".";
            return Path.Combine(outputPath, sceneGUID + "." + prefix + EntityScenesPaths.GetExtension(type));
        }

        struct SceneSectionComparer : IComparer<SceneSection>
        {
            public int Compare(SceneSection a, SceneSection b) => a.Section.CompareTo(b.Section);
        }

        internal static NativeList<SceneSection> GetSceneSections(
            EntityManager entityManager,
            Hash128 sceneGUID,
            AllocatorManager.AllocatorHandle allocator)
        {
            entityManager.GetAllUniqueSharedComponents<SceneSection>(out var sections, allocator);
            //Order sections by section id
            sections.Sort(new SceneSectionComparer());

            if (sceneGUID == default)
                throw new ArgumentException("sceneGUID may not be default value");

            {
                // test for, and remove, SceneSection instances with negative Section values.
                int s = 0;
                while (sections[s].Section < 0)
                {
                    var path = AssetDatabaseCompatibility.GuidToPath(sections[s].SceneGUID);
                    if (path == null)
                        path = "";
                    else
                        path = $"\"{path}\"";

                    UnityEngine.Debug.LogWarning($"Encountered SceneSection (sceneGUID {sections[s].SceneGUID} {path}) with invalid Section value {sections[s].Section}.  SceneSection Section values must be >= 0.  Associated entities will be ignored.");
                    s++;
                }

                if (s > 0)
                    sections.RemoveRange(0, s);
            }

            for (int s=1; s < sections.Length; ++s)
            {
                if (sections[s].SceneGUID != sceneGUID)
                    throw new ArgumentException($"sceneGUID ({sceneGUID}) must match SceneSectionGUID ({sections[s].SceneGUID})");
            }

            return sections;
        }

        static SceneSectionData[] WriteEntitySceneInternal(EntityManager entityManager, Hash128 sceneGUID,
            string sceneName, AssetImportContext importContext,
            List<ReferencedUnityObjects> sectionRefObjs, WriteEntitySceneSettings writeEntitySceneSettings)
        {
            var sceneSectionDataList = new List<SceneSectionData>();
            var sceneSectionBlobHeaders = new List<BlobAssetReference<DotsSerialization.BlobHeader>>();

            var prefabRoot = writeEntitySceneSettings.PrefabRoot;

            if (importContext != null)
                TypeDependencyCache.AddAllSystemsDependency(importContext);

            var subSectionList = GetSceneSections(entityManager, sceneGUID, Allocator.Temp);

            var weakAssetRefs = new NativeParallelHashSet<UntypedWeakReferenceId>(16, Allocator.Persistent);

            NativeArray<Entity> entitiesInMainSection;

            var sectionQuery = entityManager.CreateEntityQuery(
                new EntityQueryDesc
                {
                    All = new[] {ComponentType.ReadWrite<SceneSection>()},
                    Options = EntityQueryOptions.IncludePrefab | EntityQueryOptions.IncludeDisabledEntities
                }
            );

            var sectionBoundsQuery = entityManager.CreateEntityQuery(
                new EntityQueryDesc
                {
                    All = new[] {ComponentType.ReadWrite<SceneBoundingVolume>(), ComponentType.ReadWrite<SceneSection>()},
                    Options = EntityQueryOptions.IncludePrefab | EntityQueryOptions.IncludeDisabledEntities
                }
            );

            // filter the queries to match only the main section
            {
                var mainSection = new SceneSection { SceneGUID = sceneGUID, Section = 0 };
                sectionQuery.SetSharedComponentFilter(mainSection);
                sectionBoundsQuery.SetSharedComponentFilter(mainSection);
            }

            // It is important to remove the bounds entities before generating the remap for the external references.
            // With entity store V2, since the bounds will be removed before the entities are moved,
            // their entity indices will likely be reused in the section world. This causes those
            // external entity remapping and actual entity remapping to conflict each other.
            // It doesn't affect entity store V1, except that removing the bounds before the move prevents invalid
            // external entities to be stored in the public references dynamic buffer (as nulls).
            var mainSectionBounds = GetBoundsAndRemove(entityManager, sectionBoundsQuery);

            entitiesInMainSection = sectionQuery.ToEntityArray(Allocator.TempJob);

            // These are placeholders for section 0 that will be replaced after the other sections have been saved.
            sceneSectionDataList.Add(default);
            sceneSectionBlobHeaders.Add(default);

            {
                // Index 0 is the default value of the shared component, not an actual section
                for (int subSectionIndex = 1; subSectionIndex < subSectionList.Length; ++subSectionIndex)
                {
                    var subSection = subSectionList[subSectionIndex];
                    if (subSection.Section == 0)
                        continue;

                    sectionQuery.SetSharedComponentFilter(subSection);
                    sectionBoundsQuery.SetSharedComponentFilter(subSection);

                    var bounds = GetBoundsAndRemove(entityManager, sectionBoundsQuery);

                    var entitiesInSection = sectionQuery.ToEntityArray(Allocator.TempJob);

                    if (entitiesInSection.Length > 0)
                    {
                        var entityRemapping = entityManager.CreateEntityRemapArray(Allocator.TempJob);


                        using var sectionWorld = new World("SectionWorld");
                        var sectionManager = sectionWorld.EntityManager;

                        // Insert mapping for external references, conversion world entity to virtual index in section
                        for (int i = 0; i < entitiesInMainSection.Length; ++i)
                        {
                            var src = entitiesInMainSection[i];
                            // With entity store V2 no remapping should occur on the external references.
                            // To prevent them from being reset to null (they're not part of the set being moved),
                            // we force them to map onto themselves.
                            var dst = src;
                            EntityRemapUtility.AddEntityRemapping(ref entityRemapping, src, dst);
                        }

                        sectionManager.MoveEntitiesFrom(entityManager, sectionQuery, entityRemapping);
                        writeEntitySceneSettings.PrefabRoot = EntityRemapUtility.RemapEntity(ref entityRemapping, prefabRoot);

                        // We have to figure out the right remapping range for serializing external references.
                        // Knowing that actual entities in the section will be serialized sequentially
                        // as {0,1,2,3,...,N-1} it's only a matter of counting how many actual entities
                        // are in the section to infer that the external remapping range starts at N.

                        var externEntityIndexStart = 0;

                        unsafe
                        {
                            var entityDataAccess = sectionManager.GetCheckedEntityDataAccess();
                            var archetypes = entityDataAccess->EntityComponentStore->m_Archetypes;
                            for (int ai = 0, ac = archetypes.Length; ai < ac; ai++)
                            {
                                var chunks = archetypes[ai]->Chunks;
                                for (int ci = 0, cc = chunks.Count; ci < cc; ci++)
                                {
                                    var chunk = chunks[ci];
                                    externEntityIndexStart += chunk.Count;
                                }
                            }
                        }

                        // The remap array might not be large enough this time, because the new entities allocated
                        // in the section world can have larger indices than what the main world used.
                        // Beware that the remapping table should still accomodate the entities from the main section
                        // which might have still larger indices than what is now in the section.

                        var highestIndexInSectionWorld = sectionWorld.EntityManager.HighestEntityIndex();
                        if (highestIndexInSectionWorld + 1 > entityRemapping.Length)
                        {
                            entityRemapping.Dispose();
                            entityRemapping = CollectionHelper.CreateNativeArray<EntityRemapUtility.EntityRemapInfo>(highestIndexInSectionWorld + 1, Allocator.TempJob);
                        }


                        // When writing the scene, references to missing entities are set to Entity.Null by default
                        // (but only if they have been used, otherwise they remain untouched)
                        // We obviously don't want that to happen to our external references, so we add explicit mapping
                        // And at the same time, we put them back at the end of the effective range of real entities.
                        for (int i = 0; i < entitiesInMainSection.Length; ++i)
                        {
                            var src = entitiesInMainSection[i];
                            var dst = new Entity {Index = i + externEntityIndexStart, Version = 1};
                            EntityRemapUtility.AddEntityRemapping(ref entityRemapping, src, dst);
                        }

                        // The section component is only there to break the conversion world into different sections
                        // We don't want to store that on the disk
                        //@TODO: Component should be removed but currently leads to corrupt data file. Figure out why.
                        //sectionManager.RemoveComponent(sectionManager.UniversalQuery, typeof(SceneSection));

                        var writeResult = WriteEntitySceneSection(sectionManager, sceneGUID,
                            subSection.Section.ToString(), importContext, writeEntitySceneSettings, out var objectRefCount,
                            out var objRefs, weakAssetRefs, entityRemapping, sceneName: sceneName);
                        AddToListOrDestroy(sectionRefObjs, objRefs);

                        sceneSectionBlobHeaders.Add(writeResult.Header);

                        sceneSectionDataList.Add(new SceneSectionData
                        {
                            FileSize = writeResult.CompressedSize,
                            SceneGUID = sceneGUID,
                            ObjectReferenceCount = objectRefCount,
                            SubSectionIndex = subSection.Section,
                            BoundingVolume = bounds,
                            Codec = writeEntitySceneSettings.Codec,
                            DecompressedFileSize = writeResult.DecompressedSize,
                            ExternalEntitiesRefRange = entitiesInMainSection.Length,
                        });

                        entityRemapping.Dispose();
                    }

                    entitiesInSection.Dispose();
                }
            }

            {
                var section = new SceneSection {SceneGUID = sceneGUID, Section = 0};

                sectionQuery.SetSharedComponentFilter(section);

                // Each section will be serialized in its own world, entities that don't have a section are part of the main scene.

                // Public references array, only on the main section.
                var refInfoEntity = entityManager.CreateEntity();
                entityManager.AddBuffer<PublicEntityRef>(refInfoEntity);
                entityManager.AddSharedComponent(refInfoEntity, section);
                var publicRefs = entityManager.GetBuffer<PublicEntityRef>(refInfoEntity);

                for (int i = 0; i < entitiesInMainSection.Length; ++i)
                {
                    PublicEntityRef.Add(ref publicRefs,
                        new PublicEntityRef {entityIndex = i, targetEntity = entitiesInMainSection[i]});
                }

                UnityEngine.Debug.Assert(publicRefs.Length == entitiesInMainSection.Length);

                // Save main section
                using var sectionWorld = new World("SectionWorld");
                var sectionManager = sectionWorld.EntityManager;

                var entityRemapping = entityManager.CreateEntityRemapArray(Allocator.TempJob);
                sectionManager.MoveEntitiesFrom(entityManager, sectionQuery, entityRemapping);
                writeEntitySceneSettings.PrefabRoot = EntityRemapUtility.RemapEntity(ref entityRemapping, prefabRoot);

                // The section component is only there to break the conversion world into different sections
                // We don't want to store that on the disk
                //@TODO: Component should be removed but currently leads to corrupt data file. Figure out why.
                //sectionManager.RemoveComponent(sectionManager.UniversalQuery, typeof(SceneSection));

                var writeResult = WriteEntitySceneSection(sectionManager, sceneGUID, "0",
                    importContext, writeEntitySceneSettings, out var objectRefCount, out var objRefs, weakAssetRefs,
                    sceneName: sceneName);

                AddToListOrDestroy(sectionRefObjs, objRefs);
                sceneSectionBlobHeaders[0] = writeResult.Header;

                sceneSectionDataList[0] = new SceneSectionData
                {
                    FileSize = writeResult.CompressedSize,
                    SceneGUID = sceneGUID,
                    ObjectReferenceCount = objectRefCount,
                    SubSectionIndex = 0,
                    BoundingVolume = mainSectionBounds,
                    Codec = writeEntitySceneSettings.Codec,
                    DecompressedFileSize = writeResult.DecompressedSize
                };

                entityRemapping.Dispose();
            }

            // Save the new header
            var sceneSectionsArray = sceneSectionDataList.ToArray();
            WriteSceneHeader(sceneGUID, sceneSectionsArray, sceneName, importContext, entityManager, writeEntitySceneSettings, sceneSectionBlobHeaders);

            WriteWeakAssetRefs(weakAssetRefs, sceneGUID, importContext, writeEntitySceneSettings);

            foreach (var blobHeader in sceneSectionBlobHeaders)
            {
                blobHeader.Dispose();
            }

            weakAssetRefs.Dispose();
            sectionQuery.Dispose();
            sectionBoundsQuery.Dispose();
            entitiesInMainSection.Dispose();

            return sceneSectionsArray;
        }

        static void AddToListOrDestroy(List<ReferencedUnityObjects> sectionRefObjs, ReferencedUnityObjects objRefs)
        {
            if (objRefs != null)
                sectionRefObjs?.Add(objRefs);
            else
                UnityObject.DestroyImmediate(objRefs);
        }

        /// <summary>
        /// Write the Entity Scene to binary files
        /// </summary>
        /// <param name="scene">The EntityManager of the scene to write to binary files</param>
        /// <param name="binaryPath">The path for writing the entities</param>
        /// <param name="objectReferencesPath">The path for writing the objects</param>
        internal static void Write(EntityManager scene, string binaryPath, string objectReferencesPath)
        {
            // Write binary entity file
            using var binaryWriter = new StreamBinaryWriter(binaryPath, entityManager:scene);
            WriteEntityBinary(scene, out var objRefs, default, binaryWriter, default, new WriteEntitySceneSettings());
            WriteObjectReferences(objRefs, objectReferencesPath);
        }

        /// <summary>
        /// Read an Entity Scene from binary files
        /// </summary>
        /// <param name="scene">The EntityManager of the scene to read from binary files</param>
        /// <param name="binaryPath">The path for reading the entities</param>
        /// <param name="objectReferencesPath">The path for reading the objects</param>
        internal static void Read(EntityManager scene, string binaryPath, string objectReferencesPath)
        {
            ReferencedUnityObjects referencedUnityObjects = null;
            if (File.Exists(objectReferencesPath))
            {
                var resourceRequests = UnityEditorInternal.InternalEditorUtility.LoadSerializedFileAndForget(objectReferencesPath);
                referencedUnityObjects = (ReferencedUnityObjects)resourceRequests[0];
            }

            using (var reader = new StreamBinaryReader(binaryPath))
                SerializeUtilityHybrid.Deserialize(scene, reader, referencedUnityObjects);

            UnityObject.DestroyImmediate(referencedUnityObjects);
        }

        internal struct EntitySectionWriteResult
        {
            internal int DecompressedSize;
            internal int CompressedSize;
            internal BlobAssetReference<DotsSerialization.BlobHeader> Header;
        }

        internal static EntitySectionWriteResult WriteEntitySceneSection(EntityManager scene, Hash128 sceneGUID, string subsection,
            AssetImportContext importContext, WriteEntitySceneSettings writeEntitySceneSettings, out int objectReferenceCount, out ReferencedUnityObjects objRefs,
            NativeParallelHashSet<UntypedWeakReferenceId> weakAssetRefs,
            NativeArray<EntityRemapUtility.EntityRemapInfo> entityRemapInfos = default,
            string sceneName = null)
        {
            k_ProfileEntitiesSceneSave.Begin();

            int decompressedSize;
            int compressedSize;
            BlobAssetReference<DotsSerialization.BlobHeader> blobHeader;

            string objRefsPath;

            if (importContext != null)
            {
                string entitiesBinaryExtension = GetSceneWritePathExtension(EntityScenesPaths.PathType.EntitiesBinary, subsection);
                objRefsPath = GetSceneWritePathExtension(EntityScenesPaths.PathType.EntitiesUnityObjectReferences, subsection);

                // Write binary entity file
                var imHexName = sceneName != null ? $"{sceneName}.{subsection}.entities" : null;
                using var memoryWriter = new MemoryBinaryWriter(scene, imHexName: imHexName);
                (decompressedSize, compressedSize, blobHeader) = WriteEntityBinary(scene, out objRefs, entityRemapInfos, memoryWriter, weakAssetRefs, writeEntitySceneSettings, true);
                importContext.SetOutputArtifactData(entitiesBinaryExtension, memoryWriter.GetContentAsNativeArray());
            }
            else
            {
                Assertions.Assert.IsNotNull(writeEntitySceneSettings.OutputPath, "If an AssetImportContext is not provided, a valid WriteEntitySceneSettings.OutputPath must be passed. Both are currently null");
                string entitiesBinaryPath = GetSceneWritePath(EntityScenesPaths.PathType.EntitiesBinary, subsection, sceneGUID, writeEntitySceneSettings.OutputPath);
                objRefsPath = GetSceneWritePath(EntityScenesPaths.PathType.EntitiesUnityObjectReferences, subsection, sceneGUID, writeEntitySceneSettings.OutputPath);

                // Write binary entity file
                using var binaryWriter = new StreamBinaryWriter(FileUtil.PathToAbsolutePath(entitiesBinaryPath), entityManager:scene);
                (decompressedSize, compressedSize, blobHeader) = WriteEntityBinary(scene, out objRefs, entityRemapInfos, binaryWriter, weakAssetRefs, writeEntitySceneSettings, true);
            }

            objectReferenceCount = WriteObjectReferences(objRefs, objRefsPath, importContext);

            k_ProfileEntitiesSceneSave.End();
            return new EntitySectionWriteResult
            {
                CompressedSize = compressedSize,
                DecompressedSize = decompressedSize,
                Header = blobHeader
            };
        }

        // SaveToSerializedFileAndForget writes a reference to a non-persistent object as null unless that
        // object is itself part of the serialized set. objRefs.Array only holds the objects referenced
        // directly by the world's UnityObjectRefs (e.g. RenderMeshArray's RenderMeshArrayHost), not the
        // non-persistent objects those in turn reference (e.g. the host's procedural/instantiated meshes),
        // so without this they serialize as null. Walk the referenced ScriptableObjects and append the
        // non-persistent objects they reference to objRefs.Array, so they get embedded into the file and
        // owned/cleaned up through the array alongside the objects that reference them.
        static void CollectNestedNonPersistentReferences(ReferencedUnityObjects objRefs)
        {
            // result keeps the existing entries (and their order, which entity UnityObjectRefs index
            // into) and doubles as the work queue: any ScriptableObject we append is reached as i
            // advances, so a ScriptableObject that references another is handled transitively.
            // known is the same set of objects kept as a HashSet purely for O(1) dedup during the walk.
            var result = new List<UnityObject>(objRefs.Array);
            var known = new HashSet<UnityObject>(objRefs.Array);

            for (int i = 0; i < result.Count; i++)
            {
                var scriptableObject = result[i] as ScriptableObject;
                if (scriptableObject == null || EditorUtility.IsPersistent(scriptableObject))
                    continue;

                using var serialized = new SerializedObject(scriptableObject);
                var property = serialized.GetIterator();
                while (property.Next(true))
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference)
                        continue;

                    var reference = property.objectReferenceValue;
                    if (reference == null || EditorUtility.IsPersistent(reference))
                        continue;

                    // A referenced GameObject/Component can't be embedded here: WriteObjectReferences'
                    // GameObject branch would mark it as a per-entity companion object
                    // (CompanionObjectIndices), which it isn't. Supporting plain GameObject references
                    // would need separate handling, so warn rather than silently drop it.
                    if (reference is GameObject || reference is UnityEngine.Component)
                    {
                        Debug.LogWarning($"'{scriptableObject.name}' references {reference.GetType().Name} '{reference.name}', " +
                            "which is not a persistent asset and will not survive subscene serialization.");
                        continue;
                    }

                    if (known.Add(reference))
                        result.Add(reference);
                }
            }

            if (result.Count != objRefs.Array.Length)
                objRefs.Array = result.ToArray();
        }

        static int WriteObjectReferences(ReferencedUnityObjects objRefs, string objRefsPath, AssetImportContext importContext = null)
        {
            if (objRefs == null || objRefs.Array.Length == 0)
                return 0;

            CollectNestedNonPersistentReferences(objRefs);

            var companionObjectIndices = new List<int>();

            // Write object references
            using (k_ProfileEntitiesSceneWriteObjRefs.Auto())
            {
                var serializedObjectList = new List<UnityObject>();
                serializedObjectList.Add(objRefs);

                for (int i = 0; i != objRefs.Array.Length; i++)
                {
                    var obj = objRefs.Array[i];
                    if (obj != null && !EditorUtility.IsPersistent(obj))
                    {
                        if (obj is GameObject gameObject)
                        {
                            // Reset hide flags, otherwise they would prevent putting hybrid components in builds.
                            gameObject.hideFlags = HideFlags.None;
                            foreach (var component in gameObject.GetComponents<UnityEngine.Component>())
                                component.hideFlags = HideFlags.None;

                            serializedObjectList.Add(gameObject);
                            serializedObjectList.AddRange(gameObject.GetComponents<UnityEngine.Component>());

                            // Add companion entry, this allows us to differentiate Prefab references and Companion Objects at runtime deserialization
                            companionObjectIndices.Add(i);

                            continue;
                        }

                        if (obj is UnityEngine.Component)
                            continue;

                        if ((obj.hideFlags & HideFlags.DontSaveInBuild) == 0)
                            serializedObjectList.Add(obj);
                        else
                            objRefs.Array[i] = null;
                    }
                }

                objRefs.CompanionObjectIndices = companionObjectIndices.ToArray();

                if (importContext != null)
                {
                    var tempPath = FileUtil.GetUniqueTempPathInProject();
                    UnityEditorInternal.InternalEditorUtility.SaveToSerializedFileAndForget(serializedObjectList.ToArray(), tempPath, false);
                    importContext.SetOutputArtifactFile(objRefsPath, tempPath);
                }
                else
                {
                    UnityEditorInternal.InternalEditorUtility.SaveToSerializedFileAndForget(serializedObjectList.ToArray(), objRefsPath, false);
                }

                return objRefs.Array.Length;
            }
        }

        private static unsafe (int decompressedSize, int compressedSize, BlobAssetReference<DotsSerialization.BlobHeader>)
            WriteEntityBinary(EntityManager scene, out ReferencedUnityObjects objRefs, NativeArray<EntityRemapUtility.EntityRemapInfo> entityRemapInfos, BinaryWriter binaryWriter, NativeParallelHashSet<UntypedWeakReferenceId> weakAssetRefs,
            WriteEntitySceneSettings writeEntitySceneSettings,  bool buildBlobHeader = false)
        {
            BlobAssetReference<DotsSerialization.BlobHeader> blobHeader = default;
            SerializeUtility.Settings serializeSetting = default;
            serializeSetting.PrefabRoot = writeEntitySceneSettings.PrefabRoot;
            serializeSetting.SerializeComponentTypeNames = writeEntitySceneSettings.SerializeComponentTypeNames;

            objRefs = null;
            int decompressedSize;
            int compressedSize;

            using (var unityObjectRefs = new UnityObjectRefMap(Allocator.Temp))
            using (var entitiesWriter = new MemoryBinaryWriter(scene))
            {
                var entityRemapInfosCreated = entityRemapInfos.IsCreated;
                if (!entityRemapInfosCreated)
                {
                    entityRemapInfos = new NativeArray<EntityRemapUtility.EntityRemapInfo>(scene.HighestEntityIndex() + 1, Allocator.Temp);
                }

                blobHeader = SerializeUtility.SerializeWorldInternal(scene, entitiesWriter, unityObjectRefs,
                    entityRemapInfos, weakAssetRefs, serializeSetting, buildBlobHeader);

                SerializeUtilityHybrid.SerializeObjectReferences(unityObjectRefs.ToObjectArray(), out objRefs);

                if (!entityRemapInfosCreated)
                    entityRemapInfos.Dispose();

                decompressedSize = entitiesWriter.Length;
                compressedSize = decompressedSize;

                if (writeEntitySceneSettings.Codec != Codec.None)
                {
                    if (Hint.Unlikely(ImHexSettings.Enabled))
                        Debug.LogWarning("ImHex: .entities file is compressed — the generated .hexpat will not work. Disable compression to use ImHex debugging.");
                    var allocatorType = Allocator.Temp;
                    compressedSize = CodecService.Compress(writeEntitySceneSettings.Codec, entitiesWriter.Data, entitiesWriter.Length,
                        out var compressedData, allocatorType);
                    binaryWriter.ImHexWriteArray<byte>("CompressedEntitiesMakeSureToNotCompressOrDecompressFirst", compressedSize);
                    binaryWriter.WriteBytes(compressedData, compressedSize);
                    Memory.Unmanaged.Free(compressedData, allocatorType);
                }
                else
                {
                    if (Hint.Unlikely(ImHexSettings.Enabled))
                        binaryWriter.OverwriteImHexPattern(entitiesWriter.DetachImHexPattern());
                    binaryWriter.WriteBytes(entitiesWriter.Data, entitiesWriter.Length);
                }
            }

            return (decompressedSize, compressedSize, blobHeader);
        }

        static void WriteWeakAssetRefs(NativeParallelHashSet<UntypedWeakReferenceId> weakAssetRefs, Hash128 sceneGUID, AssetImportContext ctx, WriteEntitySceneSettings writeEntitySceneSettings)
        {
            BinaryWriter writer;

            if (ctx != null)
            {
                writer = new MemoryBinaryWriter();
            }
            else
            {
                string path = GetSceneWritePath(EntityScenesPaths.PathType.EntitiesWeakAssetRefs, "", sceneGUID, writeEntitySceneSettings.OutputPath);
                writer = new StreamBinaryWriter(FileUtil.PathToAbsolutePath(path));
            }

            var builder = new BlobBuilder(Allocator.Temp);
            ref var root = ref builder.ConstructRoot<BlobArray<UnsafeUntypedWeakReferenceId>>();
            int refCount = weakAssetRefs.Count();
            var array = builder.Allocate(ref root, refCount);

            // Stable iteration order required for reproducible artifact hashes
            var sortedRefs = new UntypedWeakReferenceId[refCount];
            int idx = 0;
            foreach (var r in weakAssetRefs)
                sortedRefs[idx++] = r;
            Array.Sort(sortedRefs, (a, b) =>
            {
                int guidCmp = a.GlobalId.AssetGUID.CompareTo(b.GlobalId.AssetGUID);
                if (guidCmp != 0) return guidCmp;
                return a.GlobalId.SceneObjectIdentifier0.CompareTo(b.GlobalId.SceneObjectIdentifier0);
            });

            for (int i = 0; i < sortedRefs.Length; i++)
            {
                array[i] = new UnsafeUntypedWeakReferenceId(sortedRefs[i]);
            }

            using (writer)
            {
                BlobAssetReferenceIO<BlobArray<UnsafeUntypedWeakReferenceId>>.Write(writer, builder, 1);

                builder.Dispose();

                if (ctx != null)
                {
                    var memoryExtension = GetSceneWritePathExtension(EntityScenesPaths.PathType.EntitiesWeakAssetRefs, "");
                    ctx.SetOutputArtifactData(memoryExtension, ((MemoryBinaryWriter) writer).GetContentAsNativeArray());
                }
            }
        }

        internal static unsafe void WriteSceneHeader(Hash128 sceneGUID, SceneSectionData[] sections, string sceneName,
            AssetImportContext ctx, EntityManager entityManager, WriteEntitySceneSettings writeEntitySceneSettings,
            List<BlobAssetReference<DotsSerialization.BlobHeader>> sceneSectionBlobHeaders)
        {
            k_ProfileEntitiesSceneSaveHeader.Begin();
            BinaryWriter writer;
            string fileHeaderPath = string.Empty;

            if (ctx != null)
            {
                writer = new MemoryBinaryWriter(entityManager);
            }
            else
            {
                fileHeaderPath = GetSceneWritePath(EntityScenesPaths.PathType.EntitiesHeader, "", sceneGUID, writeEntitySceneSettings.OutputPath);
                writer = new StreamBinaryWriter(FileUtil.PathToAbsolutePath(fileHeaderPath), entityManager:entityManager);
            }

            var builder = new BlobBuilder(Allocator.TempJob);
            ref var metaData = ref builder.ConstructRoot<SceneMetaData>();
            var sceneSectionDataArray = builder.Construct(ref metaData.Sections, sections);
            builder.AllocateString(ref metaData.SceneName, sceneName);

            SerializeSceneSectionCustomMetadata(sections, ref metaData, ref builder, sceneName, entityManager);
            long headerSize = 0;

            using (writer)
            {
                var blobAssetPtrs = new NativeArray<BlobAssetPtr>(sceneSectionBlobHeaders.Count, Allocator.Temp);
                for (int i = 0; i < sceneSectionBlobHeaders.Count; ++i)
                {
                    blobAssetPtrs[i] = sceneSectionBlobHeaders[i].ToBlobAssetPtr();
                }
                var totalBlobAssetBatchSize = SerializeUtility.CalculateBlobAssetBatchTotalSize(blobAssetPtrs, out var blobAssetOffsets);

                for (int i = 0; i < sceneSectionDataArray.Length; ++i)
                {
                    sceneSectionDataArray[i].BlobHeader.m_BlobAssetRefStorage = blobAssetOffsets[i];
                }

                blobAssetOffsets.Dispose();

                metaData.HeaderBlobAssetBatchSize = totalBlobAssetBatchSize;
                BlobAssetReferenceIO<SceneMetaData>.Write(writer, builder, SceneMetaDataSerializeUtility.CurrentFileFormatVersion);

                SerializeUtility.WriteBlobAssetBatch(writer, blobAssetPtrs, totalBlobAssetBatchSize);
                headerSize = writer.Position;
                blobAssetPtrs.Dispose();

                if (ctx != null)
                {
                    var memoryWriter = (MemoryBinaryWriter)writer;
                    string headerExtension = GetSceneWritePathExtension(EntityScenesPaths.PathType.EntitiesHeader, "");
                    ctx.SetOutputArtifactData(headerExtension, memoryWriter.GetContentAsNativeArray());
                }
            }

            builder.Dispose();

            if (headerSize > SerializeUtility.MaxSubsceneHeaderSize)
            {
                string errorMessage =
                    $"Entity scene header of scene '{sceneName}' is too large. Size = {headerSize}, Maximum size = {SerializeUtility.MaxSubsceneHeaderSize}. Decrease the number of SubScenes in '{sceneName}'.";
                Debug.LogError(errorMessage);

                if (ctx == null)
                    File.Delete(fileHeaderPath);
            }
            k_ProfileEntitiesSceneSaveHeader.End();
        }

        internal static unsafe void WriteHeader(string headerPath, ref SceneMetaData metaData, BlobBuilderArray<SceneSectionData> sectionDataArray, BlobBuilder builder)
        {
            var sectionCount = sectionDataArray.Length;
            using (var writer = new StreamBinaryWriter(headerPath))
            {
                var blobAssetPtrs = new NativeArray<BlobAssetPtr>(sectionCount, Allocator.Temp);
                for (int i = 0; i < sectionCount; ++i)
                {
                    var blobAssetRef = ((BlobAssetReference<DotsSerialization.BlobHeader>) sectionDataArray[i].BlobHeader);
                    blobAssetPtrs[i] = blobAssetRef.ToBlobAssetPtr();

                }
                var totalBlobAssetBatchSize = SerializeUtility.CalculateBlobAssetBatchTotalSize(blobAssetPtrs, out var blobAssetOffsets);

                for (int i = 0; i < sectionCount; ++i)
                {
                    sectionDataArray[i].BlobHeader.m_BlobAssetRefStorage = blobAssetOffsets[i];
                }

                blobAssetOffsets.Dispose();

                metaData.HeaderBlobAssetBatchSize = totalBlobAssetBatchSize;
                BlobAssetReferenceIO<SceneMetaData>.Write(writer, builder, SceneMetaDataSerializeUtility.CurrentFileFormatVersion);

                SerializeUtility.WriteBlobAssetBatch(writer, blobAssetPtrs, totalBlobAssetBatchSize);
                blobAssetPtrs.Dispose();
            }
        }

        private static void SerializeSceneSectionCustomMetadata(SceneSectionData[] sections, ref SceneMetaData metaData,
            ref BlobBuilder builder, string sceneName, EntityManager entityManager)
        {
            var metaDataArray = builder.Allocate(ref metaData.SceneSectionCustomMetadata, sections.Length);
            EntityQuery sectionEntityQuery = default;
            for (int i = 0; i < sections.Length; ++i)
            {
                var sectionEntity = SerializeUtility.GetSceneSectionEntity(sections[i].SubSectionIndex, entityManager, ref sectionEntityQuery, false);
                if (sectionEntity != Entity.Null)
                    SerializeSceneSectionCustomMetadata(sectionEntity, ref metaDataArray[i], ref builder, sections[i], sceneName, entityManager);
            }
        }

        private static unsafe void SerializeSceneSectionCustomMetadata(Entity sectionEntity, ref BlobArray<SceneSectionCustomMetadata> metaDataSectionArray,
            ref BlobBuilder builder, SceneSectionData sectionData, string sceneName, EntityManager entityManager)
        {
            var types = entityManager.GetComponentTypes(sectionEntity);
            int componentCount = 0;
            for (int i = 0; i < types.Length; ++i)
            {
                var type = types[i];
                if (type == ComponentType.ReadWrite<SectionMetadataSetup>())
                    continue;
                ref readonly var typeInfo = ref TypeManager.GetTypeInfo(type.TypeIndex);
                #pragma warning disable 0618 // managed API obsolete; internal/test caller still needs it.
                bool simpleComponentData = !type.IsManagedComponent && !type.IsCleanupComponent && typeInfo.Category == TypeManager.TypeCategory.ComponentData;
                #pragma warning restore 0618
                if (!simpleComponentData || typeInfo.EntityOffsetCount > 0 || typeInfo.BlobAssetRefOffsetCount > 0)
                {
                    string Amount(int value) => $"{(value == 1 ? "is" : "are")} {value}";

                    var reasons = new[]
                    {
                        #pragma warning disable 0618 // managed API obsolete; internal/test caller still needs it.
                        $"must be unmanaged ({(type.IsManagedComponent ? "it is managed" : "it is unmanaged")})",
                        #pragma warning restore 0618
                        $"must not implement {nameof(ICleanupComponentData)} ({(type.IsCleanupComponent ? "it does" : "it doesn't")})",
                        $"must implement {nameof(IComponentData)} ({(typeInfo.Category == TypeManager.TypeCategory.ComponentData ? "it does" : "it doesn't")})",
                        $"may not have any {nameof(Entity)} fields (there {Amount(typeInfo.EntityOffsetCount)})",
                        $"and may not have any BlobAssetReference fields (there {Amount(typeInfo.BlobAssetRefOffsetCount)})"
                    };

                    UnityEngine.Debug.LogError(
                        $"Can't serialize Custom Metadata {typeInfo.Type.Name} of SceneSection {sectionData.SubSectionIndex} of SubScene {sceneName}. " +
                        $"SubScene section entities may only have components that satisfy the following conditions: {string.Join(", ", reasons)}.");
                    continue;
                }
                types[componentCount++] = type;
            }
            var metadataArray = builder.Allocate(ref metaDataSectionArray, componentCount);
            for (int i = 0; i < componentCount; ++i)
            {
                var typeIndex = types[i].TypeIndex;
                ref readonly var typeInfo = ref TypeManager.GetTypeInfo(typeIndex);
                metadataArray[i].StableTypeHash = typeInfo.StableTypeHash;
                if (types[i].IsZeroSized)
                    continue;

                var componentData = entityManager.GetComponentDataRawRO(sectionEntity, typeIndex);
                var data = builder.Allocate(ref metadataArray[i].Data, typeInfo.TypeSize);
                UnsafeUtility.MemCpy(data.GetUnsafePtr(), componentData, typeInfo.TypeSize);
            }
            types.Dispose();
        }

        /// <summary>
        /// Takes dependencies on the format version of the Entity Binary File, on the Entity Scene Dependency file and the BuildConfiguration
        /// </summary>
        /// <param name="ctx">The AssetImportContext to use for taking the dependency</param>
        /// <param name="buildConfigurationGUID">The GUID of the build configuration</param>
        internal static void AddEntityBinaryFileDependencies(AssetImportContext ctx, Hash128 buildConfigurationGUID)
        {
            ctx.DependsOnCustomDependency("EntityBinaryFileFormatVersion");
            ctx.DependsOnSourceAsset(EntitiesCacheUtility.globalEntitySceneDependencyPath);

            //@TODO: This really needs to be way more precise.
            //       When conversion code accesses a specific component it should depend on that specific piece of data
            //       (Eg. adding a scene shouldn't invalidate all cached scenes...)
            if (buildConfigurationGUID.IsValid)
                ctx.DependsOnArtifact(buildConfigurationGUID);
        }

        internal static void DependOnSceneGameObjects(GUID sceneGUID, AssetImportContext context)
        {
            // Depend on with guid
            context.DependsOnSourceAsset(sceneGUID);

            // Do this guid based...
            //@TODO: Expose a method to find all actual PrefabInstances, instead of this path based hack
            var dependencies = AssetDatabase.GetDependencies(AssetDatabaseCompatibility.GuidToPath(sceneGUID));
            foreach (var dependency in dependencies)
            {
                var lowerPath = dependency.ToLower();
                if (lowerPath.EndsWith(".cs", StringComparison.Ordinal) || lowerPath.EndsWith(".dll", StringComparison.Ordinal))
                    continue; // don't setup dependencies to script assets (mono scripts)
                if (!lowerPath.EndsWith(".unity", StringComparison.Ordinal))
                {
                    GUID dependencyGUID = AssetDatabaseCompatibility.PathToGUID(dependency);
                    context.DependsOnArtifact(dependencyGUID);
                }
            }
        }

        /// <summary>
        /// Gets all the sub scenes embedded in a scene.
        /// </summary>
        /// <param name="guid">The GUID of the scene</param>
        /// <returns>A list of all sub scenes embedded in the given scene</returns>
        public static Hash128[] GetSubScenes(GUID guid)
        {
            return GameObjectSceneMetaDataImporter.GetSubScenes(guid);
        }
    }
}
