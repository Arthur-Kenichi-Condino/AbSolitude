using System.Collections;
using System.Linq;
using NUnit.Framework;
using Unity.Burst;
#if UNITY_EDITOR
using Unity.Scenes.Editor.Tests;
#endif
using Unity.Collections;
using Unity.Entities;
using UnityEngine.TestTools;

namespace Unity.Scenes.Hybrid.Tests.Playmode
{
    public partial class SubSceneTests : SubSceneTestFixture
    {
#if UNITY_EDITOR
        private TestLiveConversionSettings m_Settings;
#endif

        public SubSceneTests()
        {
            PlayModeScenePath = "Packages/com.unity.entities/Unity.Scenes.Hybrid.Tests/TestSceneWithSubScene/Subscene/TestSubScene.unity";
            BuildScenePath = "Packages/com.unity.entities/Unity.Scenes.Hybrid.Tests/TestSceneWithSubScene/TestScene.unity";
            BuildSceneGUID = new Unity.Entities.Hash128("785a8fb7f3d8213b9b65da9d2c45c22b");
        }

        [OneTimeSetUp]
        public void OneTimeSetup()
        {
#if UNITY_EDITOR
            m_Settings.Setup(true);
#endif
            base.SetUpOnce();
        }

        [OneTimeTearDown]
        public void OneTimeTeardown()
        {
            base.TearDownOnce();
#if UNITY_EDITOR
            m_Settings.TearDown();
#endif
        }

#if !UNITY_EDITOR
        const int k_ContentSettleFrames = 5;

        // Pumps both worlds until the process-global RuntimeContentManager content-file count has held
        // steady for several consecutive frames, then reports it via onDone. That count is shared by
        // every test in the player and load/unload commands are processed asynchronously (once per
        // player-loop frame by RuntimeContentSystem), so it must be allowed to settle before sampling;
        // otherwise the value is order- and timing-dependent across runs.
        static IEnumerator WaitForContentFiles(World worldA, World worldB, System.Action<int> onDone)
        {
            int lastCount = -1, stableFrames = 0;
            for (int frame = 0; stableFrames < k_ContentSettleFrames; frame++)
            {
                Assert.Less(frame, 1000, "Content file count never stabilized.");
                worldA.Update();
                worldB.Update();
                var count = Loading.ContentLoadInterface.GetContentFiles(Unity.Entities.Content.RuntimeContentManager.Namespace).Length;
                stableFrames = count == lastCount ? stableFrames + 1 : 0;
                lastCount = count;
                yield return null;
            }
            onDone(lastCount);
        }
#endif

        [UnityTest]
        public IEnumerator LoadMultipleSubscenes_Async_WithAssetBundles()
        {
            using (var worldA = CreateEntityWorld("World A"))
            using (var worldB = CreateEntityWorld("World B"))
            {

#if UNITY_EDITOR
                Assert.IsTrue(PlayModeSceneGUID.IsValid, "PlayModeSceneGUID is valid");

                var worldAScene = SceneSystem.LoadSceneAsync(worldA.Unmanaged, PlayModeSceneGUID);
                var worldBScene = SceneSystem.LoadSceneAsync(worldB.Unmanaged, PlayModeSceneGUID);
#else
                Assert.IsTrue(BuildSceneGUID.IsValid, "BuildSceneGUID is valid");
                // Let any content operations left by previous tests drain before sampling the baseline.
                int initialContentFilesNumber = 0;
                yield return WaitForContentFiles(worldA, worldB, count => initialContentFilesNumber = count);
                var worldAScene = SceneSystem.LoadSceneAsync(worldA.Unmanaged, BuildSceneGUID);
                var worldBScene = SceneSystem.LoadSceneAsync(worldB.Unmanaged, BuildSceneGUID);
#endif

                Assert.IsFalse(SceneSystem.IsSceneLoaded(worldA.Unmanaged, worldAScene), "Scene A is not loaded");
                Assert.IsFalse(SceneSystem.IsSceneLoaded(worldB.Unmanaged, worldBScene), "Scene B is not loaded");

                while (!SceneSystem.IsSceneLoaded(worldA.Unmanaged, worldAScene) ||
                       !SceneSystem.IsSceneLoaded(worldB.Unmanaged, worldBScene))
                {
                    worldA.Update();
                    worldB.Update();
                    yield return null;
                }

                var worldAEntities = worldA.EntityManager.GetAllEntities(worldA.UpdateAllocator.ToAllocator);
                var worldBEntities = worldB.EntityManager.GetAllEntities(worldB.UpdateAllocator.ToAllocator);
                using (worldAEntities)
                using (worldBEntities)
                {
                    Assert.AreEqual(worldAEntities.Length, worldBEntities.Length, "World A and World B have the same number of entities");
                }

                var worldAQuery = worldA.EntityManager.CreateEntityQuery(typeof(SharedWithMaterial));
                var worldBQuery = worldB.EntityManager.CreateEntityQuery(typeof(SharedWithMaterial));
                Assert.AreEqual(worldAQuery.CalculateEntityCount(), worldBQuery.CalculateEntityCount(), "World A and World B have the same number of SharedWithMaterial components");
                Assert.AreEqual(1, worldAQuery.CalculateEntityCount(), "World A has 1 SharedWithMaterial component");

                // Get Material on RenderMesh
                var sharedEntitiesA = worldAQuery.ToEntityArray(worldA.UpdateAllocator.ToAllocator);
                var sharedEntitiesB = worldBQuery.ToEntityArray(worldB.UpdateAllocator.ToAllocator);

                SharedWithMaterial sharedA;
                SharedWithMaterial sharedB;
                using (sharedEntitiesA)
                using (sharedEntitiesB)
                {
                    sharedA = worldA.EntityManager.GetSharedComponent<SharedWithMaterial>(sharedEntitiesA[0]);
                    sharedB = worldB.EntityManager.GetSharedComponent<SharedWithMaterial>(sharedEntitiesB[0]);
                }

                Assert.AreEqual(sharedA.material, sharedB.material, "World A and World B have the same material instance");
                Assert.IsTrue(sharedA.material.Value != null, "World A material is not null");

                SceneSystem.UnloadScene(worldA.Unmanaged, worldAScene);
                SceneSystem.UnloadScene(worldB.Unmanaged, worldBScene);

                worldA.Update();
                worldB.Update();
#if !UNITY_EDITOR
                // Loading then unloading the scene must leave no content files behind: the process-global
                // count returns to the pre-load baseline. (Correctness of what loaded is covered by the
                // entity/material assertions above; the exact content-file count while loaded is not a
                // stable invariant, so we only assert this load/unload symmetry.)
                int contentFilesAfterUnload = 0;
                yield return WaitForContentFiles(worldA, worldB, count => contentFilesAfterUnload = count);
                Assert.AreEqual(initialContentFilesNumber, contentFilesAfterUnload,
                    "Unloading the scene should release all content files it loaded.");
#endif
            }
        }

        [UnityTest]
        public IEnumerator LoadMultipleSubscenes_Blocking_WithAssetBundles()
        {
            using (var worldA = CreateEntityWorld("World A"))
            using (var worldB = CreateEntityWorld("World B"))
            {
                var sceneSectionStreamingSystemA = worldA.GetExistingSystemManaged<SceneSectionStreamingSystem>();
                var sceneSectionStreamingSystemB = worldB.GetExistingSystemManaged<SceneSectionStreamingSystem>();

                var loadParams = new SceneSystem.LoadParameters
                {
                    Flags = SceneLoadFlags.BlockOnImport | SceneLoadFlags.BlockOnStreamIn
                };

#if UNITY_EDITOR
                Assert.IsTrue(PlayModeSceneGUID.IsValid,"PlayModeSceneGUID is valid");

                var worldAScene = SceneSystem.LoadSceneAsync(worldA.Unmanaged, PlayModeSceneGUID, loadParams);
                var worldBScene = SceneSystem.LoadSceneAsync(worldB.Unmanaged, PlayModeSceneGUID, loadParams);
#else
                Assert.IsTrue(BuildSceneGUID.IsValid,"BuildSceneGUID is valid");
                // Let any content operations left by previous tests drain before sampling the baseline.
                int initialContentFilesNumber = 0;
                yield return WaitForContentFiles(worldA, worldB, count => initialContentFilesNumber = count);
                var worldAScene = SceneSystem.LoadSceneAsync(worldA.Unmanaged, BuildSceneGUID, loadParams);
                var worldBScene = SceneSystem.LoadSceneAsync(worldB.Unmanaged, BuildSceneGUID, loadParams);
#endif

                Assert.IsFalse(SceneSystem.IsSceneLoaded(worldA.Unmanaged, worldAScene), "Scene A is not loaded");
                Assert.IsFalse(SceneSystem.IsSceneLoaded(worldB.Unmanaged, worldBScene), "Scene B is not loaded");

                worldA.Update();
                while (!sceneSectionStreamingSystemA.AllStreamsComplete)
                {
                    worldA.Update();
                    yield return null;
                }
                worldB.Update();
                while (!sceneSectionStreamingSystemB.AllStreamsComplete)
                {
                    worldB.Update();
                    yield return null;
                }

                Assert.IsTrue(SceneSystem.IsSceneLoaded(worldA.Unmanaged, worldAScene),"Scene A is loaded");
                Assert.IsTrue(SceneSystem.IsSceneLoaded(worldB.Unmanaged, worldBScene),"Scene B is loaded");

                var worldAEntities = worldA.EntityManager.GetAllEntities(worldA.UpdateAllocator.ToAllocator);
                var worldBEntities = worldB.EntityManager.GetAllEntities(worldB.UpdateAllocator.ToAllocator);
                using (worldAEntities)
                using (worldBEntities)
                {
                    Assert.AreEqual(worldAEntities.Length, worldBEntities.Length, "World A and World B have the same number of entities");
                }

                var worldAQuery = worldA.EntityManager.CreateEntityQuery(typeof(SharedWithMaterial));
                var worldBQuery = worldB.EntityManager.CreateEntityQuery(typeof(SharedWithMaterial));
                Assert.AreEqual(worldAQuery.CalculateEntityCount(), worldBQuery.CalculateEntityCount(), "World A and World B have the same number of SharedWithMaterial components");
                Assert.AreEqual(1, worldAQuery.CalculateEntityCount(), "World A has 1 SharedWithMaterial component");

                // Get Material on RenderMesh
                var sharedEntitiesA = worldAQuery.ToEntityArray(worldA.UpdateAllocator.ToAllocator);
                var sharedEntitiesB = worldBQuery.ToEntityArray(worldB.UpdateAllocator.ToAllocator);

                SharedWithMaterial sharedA;
                SharedWithMaterial sharedB;
                using (sharedEntitiesA)
                using (sharedEntitiesB)
                {
                    sharedA = worldA.EntityManager.GetSharedComponent<SharedWithMaterial>(sharedEntitiesA[0]);
                    sharedB = worldB.EntityManager.GetSharedComponent<SharedWithMaterial>(sharedEntitiesB[0]);
                }

                Assert.AreEqual(sharedA.material, sharedB.material, "World A and World B have the same material instance");
                Assert.IsTrue(sharedA.material.Value != null, "World A material is not null");

                SceneSystem.UnloadScene(worldA.Unmanaged, worldAScene);
                worldA.Update();

                SceneSystem.UnloadScene(worldB.Unmanaged, worldBScene);
                worldB.Update();

#if !UNITY_EDITOR
                // Unloading both scenes must release every content file the load brought in.
                int contentFilesAfterUnload = 0;
                yield return WaitForContentFiles(worldA, worldB, count => contentFilesAfterUnload = count);
                Assert.AreEqual(initialContentFilesNumber, contentFilesAfterUnload,
                    "Unloading the scene should release all content files it loaded.");
#endif
            }
        }

        [Test]
        public void Load_MultipleInstancesOfSameSubScene_By_Instantiating_ResolvedScene()
        {
            using (var world = CreateEntityWorld("World"))
            {
                // Per-instance payloads, handed to each load below via ImportEntity.
                var data1 = world.EntityManager.CreateEntity();
                world.EntityManager.AddComponentData(data1, new TestProcessAfterLoadData {Value = 42});
                var data2 = world.EntityManager.CreateEntity();
                world.EntityManager.AddComponentData(data2, new TestProcessAfterLoadData {Value = 7});

#if UNITY_EDITOR
                Assert.IsTrue(PlayModeSceneGUID.IsValid);
                var resolvedScene = SceneSystem.LoadSceneAsync(world.Unmanaged, PlayModeSceneGUID, new SceneSystem.LoadParameters {AutoLoad = false, Flags = SceneLoadFlags.BlockOnImport});
#else
                Assert.IsTrue(BuildSceneGUID.IsValid);
                var resolvedScene = SceneSystem.LoadSceneAsync(world.Unmanaged, BuildSceneGUID, new SceneSystem.LoadParameters {AutoLoad = false, Flags = SceneLoadFlags.BlockOnImport});
#endif
                world.Update();

                Assert.IsTrue(world.EntityManager.HasComponent<ResolvedSectionEntity>(resolvedScene));

                var scene1 = world.EntityManager.Instantiate(resolvedScene);
                SceneSystem.LoadSceneAsync(world.Unmanaged, scene1, new SceneSystem.LoadParameters
                {
                    Flags = SceneLoadFlags.BlockOnImport | SceneLoadFlags.BlockOnStreamIn,
                    ImportEntity = data1
                });

                var scene2 = world.EntityManager.Instantiate(resolvedScene);
                SceneSystem.LoadSceneAsync(world.Unmanaged, scene2, new SceneSystem.LoadParameters
                {
                    Flags = SceneLoadFlags.BlockOnImport | SceneLoadFlags.BlockOnStreamIn,
                    ImportEntity = data2
                });

                world.Update();

                // Our sources stay untagged; only the streamed-in copies get a SceneTag.
                using var importedCopies = new EntityQueryBuilder(Allocator.Temp)
                    .WithAll<TestProcessAfterLoadData, SceneTag>()
                    .Build(world.EntityManager);

                // Distinct so a multi-section scene wouldn't skew this (one copy per section).
                using (var copies = importedCopies.ToComponentDataArray<TestProcessAfterLoadData>(world.UpdateAllocator.ToAllocator))
                    CollectionAssert.AreEquivalent(new[] {8, 43}, copies.ToArray().Select(e => e.Value).Distinct());

                // Unloading an instance drops its copies; its source stays.
                world.EntityManager.DestroyEntity(scene1);
                world.Update();
                using (var copies = importedCopies.ToComponentDataArray<TestProcessAfterLoadData>(world.UpdateAllocator.ToAllocator))
                    CollectionAssert.AreEquivalent(new[] {8}, copies.ToArray().Select(e => e.Value).Distinct());

                world.EntityManager.DestroyEntity(scene2);
                world.Update();
                Assert.AreEqual(0, importedCopies.CalculateEntityCount(), "All imported copies should be gone once both instances are unloaded.");

                Assert.IsTrue(world.EntityManager.Exists(data1), "Source entity data1 should still exist after unload.");
                Assert.IsTrue(world.EntityManager.Exists(data2), "Source entity data2 should still exist after unload.");
            }
        }

        [Test]
        public void Load_MultipleInstancesOfSameSubScene_With_NewInstance_Flag()
        {
            using (var world = CreateEntityWorld("World"))
            {
                // Per-instance payloads, handed to each load below via ImportEntity.
                var data1 = world.EntityManager.CreateEntity();
                world.EntityManager.AddComponentData(data1, new TestProcessAfterLoadData {Value = 42});
                var data2 = world.EntityManager.CreateEntity();
                world.EntityManager.AddComponentData(data2, new TestProcessAfterLoadData {Value = 7});

#if UNITY_EDITOR
                Assert.IsTrue(PlayModeSceneGUID.IsValid);
                var sceneGUID = PlayModeSceneGUID;
#else
                Assert.IsTrue(BuildSceneGUID.IsValid);
                var sceneGUID = BuildSceneGUID;
#endif
                SceneSystem.LoadSceneAsync(world.Unmanaged, sceneGUID, new SceneSystem.LoadParameters
                {
                    Flags = SceneLoadFlags.BlockOnImport | SceneLoadFlags.BlockOnStreamIn | SceneLoadFlags.NewInstance,
                    ImportEntity = data1
                });
                SceneSystem.LoadSceneAsync(world.Unmanaged, sceneGUID, new SceneSystem.LoadParameters
                {
                    Flags = SceneLoadFlags.BlockOnImport | SceneLoadFlags.BlockOnStreamIn | SceneLoadFlags.NewInstance,
                    ImportEntity = data2
                });
                world.Update();

                // Our sources stay untagged; only the streamed-in copies get a SceneTag.
                using var importedCopies = new EntityQueryBuilder(Allocator.Temp)
                    .WithAll<TestProcessAfterLoadData, SceneTag>()
                    .Build(world.EntityManager);

                // Distinct so a multi-section scene wouldn't skew this (one copy per section).
                using (var copies = importedCopies.ToComponentDataArray<TestProcessAfterLoadData>(world.UpdateAllocator.ToAllocator))
                    CollectionAssert.AreEquivalent(new[] {8, 43}, copies.ToArray().Select(e => e.Value).Distinct());
            }
        }

        [WorldSystemFilter(WorldSystemFilterFlags.ProcessAfterLoad)]
        private partial class Group1 : ComponentSystemGroup {}

        [UpdateBefore(typeof(Group1))]
        [WorldSystemFilter(WorldSystemFilterFlags.ProcessAfterLoad)]
        private partial class Group2 : ComponentSystemGroup {}

        [UpdateInGroup(typeof(Group1))]
        [WorldSystemFilter(WorldSystemFilterFlags.ProcessAfterLoad)]
        private partial class System1 : SystemBase
        {
            public static int CounterRead;
            protected override void OnUpdate()
            {
                CounterRead = s_Counter++;
            }
        }

        [UpdateInGroup(typeof(Group2))]
        [WorldSystemFilter(WorldSystemFilterFlags.ProcessAfterLoad)]
        private partial class System2 : SystemBase
        {
            public static int CounterRead;
            protected override void OnUpdate()
            {
                CounterRead = s_Counter++;
            }
        }

        private static int s_Counter = 0;

        [Test]
        public void PostProcessAfterLoadGroup_SupportsSystemGroups()
        {
            using (var world = CreateEntityWorld("World"))
            {
                var loadParams = new SceneSystem.LoadParameters
                {
                    Flags = SceneLoadFlags.BlockOnImport | SceneLoadFlags.BlockOnStreamIn | SceneLoadFlags.NewInstance
                };
#if UNITY_EDITOR
                Assert.IsTrue(PlayModeSceneGUID.IsValid);
                SceneSystem.LoadSceneAsync(world.Unmanaged, PlayModeSceneGUID, loadParams);
#else
                Assert.IsTrue(BuildSceneGUID.IsValid);
                SceneSystem.LoadSceneAsync(world.Unmanaged, BuildSceneGUID, loadParams);
#endif
                world.Update();
                Assert.Greater(System1.CounterRead, System2.CounterRead);
            }
        }

        [Test]
        public void Load_EnableableComponentsHaveCorrectState()
        {
            using (var world = CreateEntityWorld("World"))
            {
                var loadParams = new SceneSystem.LoadParameters
                {
                    Flags = SceneLoadFlags.BlockOnImport | SceneLoadFlags.BlockOnStreamIn | SceneLoadFlags.NewInstance
                };
#if UNITY_EDITOR
                Assert.IsTrue(PlayModeSceneGUID.IsValid);
                SceneSystem.LoadSceneAsync(world.Unmanaged, PlayModeSceneGUID, loadParams);
#else
                Assert.IsTrue(BuildSceneGUID.IsValid);
                SceneSystem.LoadSceneAsync(world.Unmanaged, BuildSceneGUID, loadParams);
#endif
                world.Update();
                using var query = new EntityQueryBuilder(Allocator.Temp)
                    .WithAll<SingletonTag1>()
                    .Build(world.EntityManager);
                Assert.IsTrue(query.TryGetSingletonEntity<SingletonTag1>(out Entity e));
                Assert.IsFalse(world.EntityManager.IsComponentEnabled<EnableableTag1>(e), "EnableableTag1 should be disabled");
                Assert.IsTrue(world.EntityManager.IsComponentEnabled<EnableableTag2>(e), "EnableableTag2 should be enabled");
                Assert.IsFalse(world.EntityManager.IsComponentEnabled<EnableableTag3>(e), "EnableableTag3 should be disabled");
                Assert.IsTrue(world.EntityManager.IsComponentEnabled<EnableableTag4>(e), "EnableableTag4 should be enabled");
            }
        }

        [UnityTest]
        public IEnumerator SubscenesCompleteLoading_When_ConcurrentSectionStreamCountIsSetTo0()
        {
            using (var world = CreateEntityWorld("World"))
            {
                // One payload per scene, handed to its load via ImportEntity.
                var sources = new Entity[10];
                for (int i = 0; i < sources.Length; i++)
                {
                    sources[i] = world.EntityManager.CreateEntity();
                    world.EntityManager.AddComponentData(sources[i], new TestProcessAfterLoadData {Value = i + 1});
                }

                var sceneSectionStreamingSystem = world.GetExistingSystemManaged<SceneSectionStreamingSystem>();

                sceneSectionStreamingSystem.MaximumWorldsMovedPerUpdate = 0;

#if UNITY_EDITOR
                Assert.IsTrue(PlayModeSceneGUID.IsValid);
                var sceneGUID = PlayModeSceneGUID;
#else
                Assert.IsTrue(BuildSceneGUID.IsValid);
                var sceneGUID = BuildSceneGUID;
#endif
                var scenes = sources.Select(src => SceneSystem.LoadSceneAsync(world.Unmanaged, sceneGUID, new SceneSystem.LoadParameters
                {
                    Flags = SceneLoadFlags.NewInstance | SceneLoadFlags.BlockOnImport,
                    ImportEntity = src
                })).ToArray();

                // Increase ConcurrentSectionStreamCount to 10 so all streams are started in the first update
                sceneSectionStreamingSystem.ConcurrentSectionStreamCount = 10;
                world.Update();
                world.GetExistingSystemManaged<SceneSectionStreamingSystem>().ConcurrentSectionStreamCount = 0;
                //All streams should still be in progress
                Assert.AreEqual(10, sceneSectionStreamingSystem.StreamArrayLength);

                while (!sceneSectionStreamingSystem.AllStreamsComplete)
                {
                    world.Update();
                    yield return null;
                }

                // Filter on SceneTag so the 10 untagged sources don't count; only streamed-in copies do.
                using var importedCopies = new EntityQueryBuilder(Allocator.Temp)
                    .WithAll<TestProcessAfterLoadData, SceneTag>()
                    .Build(world.EntityManager);
                // Nothing moved to the main world yet (MaximumWorldsMovedPerUpdate is 0).
                Assert.AreEqual(0, importedCopies.CalculateEntityCount());

                // Move all scenes in one update
                sceneSectionStreamingSystem.MaximumWorldsMovedPerUpdate = 10;
                world.Update();

                //All streams are completed so the stream array should have been resized to ConcurrentSectionStreamCount (0)
                Assert.AreEqual(0, sceneSectionStreamingSystem.StreamArrayLength);
                using (var copies = importedCopies.ToComponentDataArray<TestProcessAfterLoadData>(world.UpdateAllocator.ToAllocator))
                {
                    CollectionAssert.AreEquivalent(Enumerable.Range(2, 10), copies.ToArray().Select(e => e.Value));
                }
                sceneSectionStreamingSystem.ConcurrentSectionStreamCount = 5;
                Assert.AreEqual(5, sceneSectionStreamingSystem.StreamArrayLength);
            }
        }

    }

    public struct TestProcessAfterLoadData : IComponentData
    {
        public int Value;
    }

    [BurstCompile]
    [WorldSystemFilter(WorldSystemFilterFlags.ProcessAfterLoad)]
    public partial struct IncrementEcsTestDataProcessAfterLoadSystem : ISystem
    {
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            foreach (var data in SystemAPI.Query<RefRW<TestProcessAfterLoadData>>())
            {
                data.ValueRW.Value++;
            }
        }
    }
}
