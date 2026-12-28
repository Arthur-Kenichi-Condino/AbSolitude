using System;
using Unity.Entities;
using Unity.Scenes.Hybrid.Tests.Playmode;
using UnityEngine;

namespace Unity.Scenes.Hybrid.Tests
{
    public struct SharedWithMaterial : ISharedComponentData, IEquatable<SharedWithMaterial>
    {
        public UnityObjectRef<Material> material;

        public bool Equals(SharedWithMaterial other)
        {
            return material.Equals(other.material);
        }

        public override bool Equals(object obj)
        {
            return obj is SharedWithMaterial other && Equals(other);
        }

        public override int GetHashCode()
        {
            return material.GetHashCode();
        }
    }

    [DisallowMultipleComponent]
    public class AuthoringWithMaterial : MonoBehaviour
    {
        //The Monobehaviour requires no Material since the SubSceneTests.GetBasicMaterial()
        //now adds a SharedWithMaterial component through loading an asset.
    }

    public struct SingletonTag1 : IComponentData {}
    public struct EnableableTag1 : IComponentData, IEnableableComponent {}
    public struct EnableableTag2 : IComponentData, IEnableableComponent {}
    public struct EnableableTag3 : IComponentData, IEnableableComponent {}
    public struct EnableableTag4 : IComponentData, IEnableableComponent {}

    public class AuthoringWithMaterialBaker : Baker<AuthoringWithMaterial>
    {
        public override void Bake(AuthoringWithMaterial authoring)
        {
            // This test shouldn't require transform components
            var entity = GetEntity(TransformUsageFlags.None);
            // The material asset must be created before on the main thread not at import time
            AddSharedComponent(entity, new SharedWithMaterial(){material = SubSceneTests.GetBasicMaterial()});

            AddComponent<SingletonTag1>(entity); // Add a non-enableable tag we can search for as a singleton
            AddComponent<EnableableTag1>(entity);
            SetComponentEnabled<EnableableTag1>(entity, false);
            AddComponent<EnableableTag2>(entity);
            SetComponentEnabled<EnableableTag2>(entity, true);
            AddComponent<EnableableTag3>(entity);
            SetComponentEnabled<EnableableTag3>(entity, false);
            AddComponent<EnableableTag4>(entity);
            SetComponentEnabled<EnableableTag4>(entity, true);
        }
    }
}
