using NUnit.Framework;
using Unity.Collections;

namespace Unity.Entities.Tests
{
    [TestFixture]
    sealed class CopyEntitiesFromTests : EntityDifferTestFixture
    {
        void CreateTestData(out Entity entity, int value)
        {
            entity = SrcEntityManager.CreateEntity();
            #pragma warning disable 0618 // managed API obsolete; internal/test caller still needs it.
            SrcEntityManager.AddComponentData(entity, new EcsTestData(value));
            #pragma warning restore 0618
            SrcEntityManager.AddSharedComponent(entity, new EcsTestSharedComp(6));
        }

        void TestValues(Entity entity, int componentDataValue, int componentChunkValue)
        {
            #pragma warning disable 0618 // managed API obsolete; internal/test caller still needs it.
            Assert.AreEqual(componentDataValue, DstEntityManager.GetComponentData<EcsTestData>(entity).value);
            #pragma warning restore 0618
            Assert.AreEqual(6, DstEntityManager.GetSharedComponent<EcsTestSharedComp>(entity).value);
            Assert.AreEqual(componentChunkValue, DstEntityManager.GetChunkComponentData<EcsTestData2>(entity).value0);
        }

        [Test]
        public void CopyEntitiesToOtherWorld()
        {
            CreateTestData(out var entity0, 5);
            CreateTestData(out var entity1, 6);

            #pragma warning disable 0618 // managed API obsolete; internal/test caller still needs it.
            SrcEntityManager.AddComponentData(entity0, new EcsTestDataEntity { value0 = 0, value1 = entity1 });
            SrcEntityManager.AddComponentData(entity1, new Disabled());
            SrcEntityManager.AddComponentData(entity1, new Prefab());
            #pragma warning restore 0618

            SrcEntityManager.AddChunkComponentData(SrcEntityManager.UniversalQuery, new EcsTestData2(7));

            using (var srcEntities = new NativeArray<Entity>(new[] { entity0, entity1 }, Allocator.Temp))
            using (var dstEntities = new NativeArray<Entity>(2, Allocator.Temp))
            {
                // create extra entities to ensure entity id's aren't the same by accident
                DstEntityManager.CreateEntity();

                DstEntityManager.CopyEntitiesFrom(SrcEntityManager, srcEntities, dstEntities);

                TestValues(dstEntities[0], 5, 0);
                #pragma warning disable 0618 // managed API obsolete; internal/test caller still needs it.
                Assert.AreEqual(dstEntities[1], DstEntityManager.GetComponentData<EcsTestDataEntity>(dstEntities[0]).value1);
                #pragma warning restore 0618
                Assert.IsFalse(DstEntityManager.HasComponent<EcsTestDataEntity>(dstEntities[1]));

                // Prefab & Disabled tag is kept in the clone - this is a copy not instantiate semantic
                Assert.IsFalse(DstEntityManager.HasComponent<Disabled>(dstEntities[0]));
                Assert.IsFalse(DstEntityManager.HasComponent<Prefab>(dstEntities[0]));
                Assert.IsTrue(DstEntityManager.HasComponent<Disabled>(dstEntities[1]));
                Assert.IsTrue(DstEntityManager.HasComponent<Prefab>(dstEntities[1]));

                TestValues(dstEntities[1], 6, 0);
            }

            Assert.AreEqual(2, SrcEntityManager.UniversalQuery.CalculateEntityCount());
            Assert.AreEqual(3, DstEntityManager.UniversalQuery.CalculateEntityCount());

            SrcEntityManager.Debug.CheckInternalConsistency();
            DstEntityManager.Debug.CheckInternalConsistency();
        }
    }
}
