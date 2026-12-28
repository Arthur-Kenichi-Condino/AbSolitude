using System;
using Unity.Entities;
using UnityEngine;

namespace Unity.Entities.Tests
{
    [DisallowMultipleComponent]
    public class StrongMaterialRefComponentAuthoring : MonoBehaviour
    {
        public Material material;
    }

    public struct StrongMaterialRefComponent : ISharedComponentData, IEquatable<StrongMaterialRefComponent>
    {
        public UnityObjectRef<Material> materialRef;

        public bool Equals(StrongMaterialRefComponent other)
        {
            return materialRef.Equals(other.materialRef);
        }

        public override bool Equals(object obj)
        {
            return obj is StrongMaterialRefComponent other && Equals(other);
        }

        public override int GetHashCode()
        {
            return materialRef.GetHashCode();
        }
    }

    public class StrongMaterialRefComponentAuthoringBaker : Baker<StrongMaterialRefComponentAuthoring>
    {
        public override void Bake(StrongMaterialRefComponentAuthoring authoring)
        {
            // This test shouldn't require transform components
            var entity = GetEntity(TransformUsageFlags.None);
            AddSharedComponent(entity, new StrongMaterialRefComponent { materialRef = authoring.material });
        }
    }
}
