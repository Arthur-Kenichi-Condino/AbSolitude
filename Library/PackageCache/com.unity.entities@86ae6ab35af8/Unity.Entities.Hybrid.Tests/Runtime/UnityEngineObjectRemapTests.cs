using System;
using NUnit.Framework;
using UnityEngine;

namespace Unity.Entities.Tests
{
    public class UnityEngineObjectRemapTests : ECSTestsFixture
    {
        class RemapTestBehaviour : MonoBehaviour
        {
        }

        [Test]
        public unsafe void RemapEntityReferences_ThrowsForUnityEngineObject()
        {
            var gameObject = new GameObject("RemapTestBehaviour", typeof(RemapTestBehaviour));

            var managedObjectRemap = new ManagedObjectRemap();
            Assert.Throws<ArgumentException>(() =>
            {
                var local = (object) gameObject;
                managedObjectRemap.RemapEntityReferences(ref local, null);
            });
        }

        [Test]
        public unsafe void RemapEntityReferencesForPrefab_ThrowsForUnityEngineObject()
        {
            var gameObject = new GameObject("RemapTestBehaviour", typeof(RemapTestBehaviour));

            var managedObjectRemap = new ManagedObjectRemap();
            Assert.Throws<ArgumentException>(() =>
            {
                var local = (object) gameObject;
                managedObjectRemap.RemapEntityReferencesForPrefab(ref local, null, null, 0);
            });
        }
    }
}
