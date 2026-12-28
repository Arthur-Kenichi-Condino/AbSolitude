using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Unity.Entities;
using Unity.Entities.Tests;
using UnityEngine;

namespace Unity.Entities.Hybrid.Tests
{
    public class CompanionComponentTestFixture
    {
        protected World m_PreviousWorld;
        protected World m_World;
        protected EntityManager m_Manager;

        protected List<GameObject> m_GameObjects = new List<GameObject>();

        protected GameObject CreateGameObject()
        {
            var go = new GameObject();
            m_GameObjects.Add(go);
            return go;
        }

#if !UNITY_DISABLE_MANAGED_COMPONENTS
        /// <summary>
        /// Fetches a live companion component for <paramref name="entity"/> via both readers and asserts
        /// they return the same instance: the GameObject path via <see cref="CompanionLink"/> and the
        /// unmanaged <see cref="CompanionComponent{T}"/> wrapper. Use at every test site that reads a
        /// companion component, so drift in the wrapper's target surfaces immediately.
        /// </summary>
        public static T AssertCompanionReadersAgree<T>(EntityManager em, Entity entity) where T : Component
        {
            var go = em.GetComponentData<CompanionLink>(entity).Companion.Value;
            Assert.IsFalse(go == null, "CompanionLink resolves to a null/destroyed GameObject");
            var viaLink = go.GetComponent<T>();
            var viaUnmanaged = em.GetCompanion<T>(entity);
            Assert.IsNotNull(viaLink, $"CompanionLink GameObject has no {typeof(T).Name} component");
            Assert.AreSame(viaLink, viaUnmanaged,
                $"unmanaged {nameof(CompanionComponentExtensions.GetCompanion)}<{typeof(T).Name}> disagrees with the CompanionLink path");
            return viaLink;
        }
#endif

        [SetUp]
        virtual public void Setup()
        {
            m_PreviousWorld = World.DefaultGameObjectInjectionWorld;
            m_World = TestWorldSetup.CreateEntityWorld("Test World", false);
            World.DefaultGameObjectInjectionWorld = m_World;
            m_Manager = m_World.EntityManager;
        }

        [TearDown]
        virtual public void TearDown()
        {
            if (m_World.IsCreated)
            {
                m_World.Dispose();
                m_World = null;

                World.DefaultGameObjectInjectionWorld = m_PreviousWorld;
                m_PreviousWorld = null;
                m_Manager = default;
            }

            foreach (var go in m_GameObjects)
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
