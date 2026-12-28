using System.Collections.Generic;
using NUnit.Framework;
using Unity.Entities.Serialization;
using Unity.Mathematics;
using Unity.PerformanceTesting;

namespace Unity.Entities.Hybrid.PerformanceTests
{
    struct PerfTestData1 : IComponentData
    {
        public int Value;
    }

    struct PerfTestData2 : IComponentData
    {
        public int Value0;
        public int Value1;
    }

    struct PerfTestData3 : IComponentData
    {
        public float3 Value;
    }

    struct PerfTestData4 : IComponentData
    {
        public int Value;
        public float FloatValue;
    }

    struct PerfTestData5 : IComponentData
    {
        public double Value;
    }

    struct PerfTestBufferElement : IBufferElementData
    {
        public int Value;
    }

    struct PerfTestEnableable : IComponentData, IEnableableComponent
    {
        public int Value;
    }

    [TestFixture]
    public class SerializeWorldPerformanceTests
    {
        static IEnumerable<int> EntityCounts()
        {
            yield return 100;
            yield return 1000;
            yield return 2000;
        }

        [Test, Performance]
        public void SerializeWorld_SingleArchetype([ValueSource(nameof(EntityCounts))] int entityCount)
        {
            using var world = new World("SerializeTest");
            var em = world.EntityManager;

            var archetype = em.CreateArchetype(typeof(PerfTestData1), typeof(PerfTestData2));
            for (int i = 0; i < entityCount; i++)
            {
                var e = em.CreateEntity(archetype);
                em.SetComponentData(e, new PerfTestData1 { Value = i });
                em.SetComponentData(e, new PerfTestData2 { Value0 = i, Value1 = i * 2 });
            }

            Measure.Method(() =>
            {
                using var writer = new MemoryBinaryWriter(em);
                SerializeUtility.SerializeWorld(em, writer);
            })
            .WarmupCount(2)
            .MeasurementCount(10)
            .Run();
        }

        [Test, Performance]
        public void SerializeWorld_MultipleArchetypes([ValueSource(nameof(EntityCounts))] int entityCount)
        {
            using var world = new World("SerializeTest");
            var em = world.EntityManager;

            var archetypeA = em.CreateArchetype(typeof(PerfTestData1));
            var archetypeB = em.CreateArchetype(typeof(PerfTestData1), typeof(PerfTestData2));
            var archetypeC = em.CreateArchetype(typeof(PerfTestData1), typeof(PerfTestData3));
            var archetypeD = em.CreateArchetype(typeof(PerfTestData1), typeof(PerfTestData2), typeof(PerfTestData3));
            var archetypeE = em.CreateArchetype(typeof(PerfTestData1), typeof(PerfTestData4), typeof(PerfTestData5));

            var archetypes = new[] { archetypeA, archetypeB, archetypeC, archetypeD, archetypeE };

            for (int i = 0; i < entityCount; i++)
            {
                var archetype = archetypes[i % archetypes.Length];
                em.CreateEntity(archetype);
            }

            Measure.Method(() =>
            {
                using var writer = new MemoryBinaryWriter(em);
                SerializeUtility.SerializeWorld(em, writer);
            })
            .WarmupCount(2)
            .MeasurementCount(10)
            .Run();
        }

        [Test, Performance]
        public void SerializeWorld_WithBuffers([ValueSource(nameof(EntityCounts))] int entityCount)
        {
            using var world = new World("SerializeTest");
            var em = world.EntityManager;

            var archetype = em.CreateArchetype(typeof(PerfTestData1), typeof(PerfTestBufferElement));

            for (int i = 0; i < entityCount; i++)
            {
                var e = em.CreateEntity(archetype);
                em.SetComponentData(e, new PerfTestData1 { Value = i });
                var buffer = em.GetBuffer<PerfTestBufferElement>(e);
                for (int j = 0; j < 5; j++)
                    buffer.Add(new PerfTestBufferElement { Value = i * 10 + j });
            }

            Measure.Method(() =>
            {
                using var writer = new MemoryBinaryWriter(em);
                SerializeUtility.SerializeWorld(em, writer);
            })
            .WarmupCount(2)
            .MeasurementCount(10)
            .Run();
        }

        [Test, Performance]
        public void SerializeWorld_WithLinkedEntityGroup([ValueSource(nameof(EntityCounts))] int entityCount)
        {
            using var world = new World("SerializeTest");
            var em = world.EntityManager;

            var archetype = em.CreateArchetype(typeof(PerfTestData1), typeof(LinkedEntityGroup));

            for (int i = 0; i < entityCount; i++)
            {
                var root = em.CreateEntity(archetype);
                em.SetComponentData(root, new PerfTestData1 { Value = i });
                var leg = em.GetBuffer<LinkedEntityGroup>(root);
                leg.Add(new LinkedEntityGroup { Value = root });
                for (int j = 0; j < 2; j++)
                {
                    var child = em.CreateEntity(typeof(PerfTestData1));
                    leg.Add(new LinkedEntityGroup { Value = child });
                }
            }

            Measure.Method(() =>
            {
                using var writer = new MemoryBinaryWriter(em);
                SerializeUtility.SerializeWorld(em, writer);
            })
            .WarmupCount(2)
            .MeasurementCount(10)
            .Run();
        }

        [Test, Performance]
        public void SerializeWorld_ManyComponentTypes([ValueSource(nameof(EntityCounts))] int entityCount)
        {
            using var world = new World("SerializeTest");
            var em = world.EntityManager;

            var archetype = em.CreateArchetype(typeof(PerfTestData1), typeof(PerfTestData2),
                typeof(PerfTestData3), typeof(PerfTestData4), typeof(PerfTestData5));

            for (int i = 0; i < entityCount; i++)
                em.CreateEntity(archetype);

            Measure.Method(() =>
            {
                using var writer = new MemoryBinaryWriter(em);
                SerializeUtility.SerializeWorld(em, writer);
            })
            .WarmupCount(2)
            .MeasurementCount(10)
            .Run();
        }

        [Test, Performance]
        public void SerializeWorld_WithDisabledComponents([ValueSource(nameof(EntityCounts))] int entityCount)
        {
            using var world = new World("SerializeTest");
            var em = world.EntityManager;

            var archetype = em.CreateArchetype(typeof(PerfTestData1), typeof(PerfTestEnableable));

            for (int i = 0; i < entityCount; i++)
            {
                var e = em.CreateEntity(archetype);
                em.SetComponentData(e, new PerfTestData1 { Value = i });
                em.SetComponentData(e, new PerfTestEnableable { Value = i });
                if (i % 3 == 0)
                    em.SetComponentEnabled<PerfTestEnableable>(e, false);
            }

            Measure.Method(() =>
            {
                using var writer = new MemoryBinaryWriter(em);
                SerializeUtility.SerializeWorld(em, writer);
            })
            .WarmupCount(2)
            .MeasurementCount(10)
            .Run();
        }
    }
}
