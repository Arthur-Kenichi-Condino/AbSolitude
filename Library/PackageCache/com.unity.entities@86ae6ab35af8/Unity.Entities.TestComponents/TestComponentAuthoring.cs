using UnityEngine;

namespace Unity.Entities.Tests
{
    [AddComponentMenu("")]
    public class TestComponentAuthoring : MonoBehaviour
    {
        public int IntValue;
        public Material Material;

        public struct UnmanagedTestComponent : IComponentData
        {
            public int IntValue;
        }

        class Baker : Baker<TestComponentAuthoring>
        {
            public override void Bake(TestComponentAuthoring authoring)
            {
                // This test might require transform components
                var entity = GetEntity(TransformUsageFlags.Dynamic);
                AddComponent(entity, new TestComponentAuthoring.UnmanagedTestComponent
                {
                    IntValue = authoring.IntValue
                });
            }
        }
    }
}
