using System;
using NUnit.Framework;
using Unity.Entities.Hybrid.Tests;
using Unity.Entities.Tests.Conversion;
using Unity.PerformanceTesting;
using Unity.Scenes.Editor.Tests;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Unity.Entities.Hybrid.PerformanceTests
{
    [Serializable]
    [TestFixture]
    public class BakeScenePerformanceTests
    {
        [SerializeField] TestWithCustomDefaultGameObjectInjectionWorld m_DefaultWorld;
        [SerializeField] TestWithObjects m_Objects;
        [SerializeField] TestWithTempAssets m_Assets;

        [SetUp]
        public void SetUp()
        {
            m_DefaultWorld.Setup(true);
            m_Objects.SetUp();
            m_Assets.SetUp();
        }

        [TearDown]
        public void TearDown()
        {
            m_DefaultWorld.TearDown();
            m_Objects.TearDown();
            m_Assets.TearDown();
        }

        [Test, Performance]
        public void BakeScene_SimpleGameObjects([Values(100, 1000, 2000)] int numObjects)
        {
            var scene = SubSceneTestsHelper.CreateScene(m_Assets.GetNextPath() + ".unity");
            for (int i = 0; i < numObjects; i++)
            {
                var go = m_Objects.CreateGameObject($"GO{i}");
                SceneManager.MoveGameObjectToScene(go, scene);
            }

            using (var bakingWorld = new World("FullBake"))
            using (var blobAssetStore = new BlobAssetStore(128))
            {
                var bakingSettings = new BakingSettings(
                    BakingUtility.BakingFlags.GameViewLiveConversion |
                    BakingUtility.BakingFlags.AddEntityGUID,
                    blobAssetStore);

                Measure.Method(() => { BakingUtility.BakeScene(bakingWorld, scene, bakingSettings, false, null); })
                    .WarmupCount(2)
                    .MeasurementCount(10)
                    .Run();
            }
        }
    }
}
