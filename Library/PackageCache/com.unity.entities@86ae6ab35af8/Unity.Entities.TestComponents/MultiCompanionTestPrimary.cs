#if !UNITY_DISABLE_MANAGED_COMPONENTS
using UnityEngine;

[assembly: Unity.Entities.RegisterGenericComponentType(typeof(Unity.Entities.CompanionComponent<Unity.Entities.Tests.MultiCompanionTestPrimary>))]

namespace Unity.Entities.Tests
{
    // Authoring MonoBehaviour designed to bake into a companion entity carrying two
    // CompanionComponent<T> wrappers — its own plus one for a sibling MultiCompanionTestSibling
    // on the same GameObject. Mirrors the Volume + collider baker pattern that VolumeCompanionBaker
    // uses, so tests can exercise multi-companion-on-one-entity scenarios without needing a real SRP.
    [AddComponentMenu("")]
    public class MultiCompanionTestPrimary : MonoBehaviour
    {
        public int Value;
    }

    class MultiCompanionTestBaker : Baker<MultiCompanionTestPrimary>
    {
        public override void Bake(MultiCompanionTestPrimary authoring)
        {
            var entity = GetEntity(TransformUsageFlags.Dynamic);
            this.AddCompanion(entity, authoring);
            var sibling = GetComponent<MultiCompanionTestSibling>();
            if (sibling != null)
                this.AddCompanion(entity, sibling);
        }
    }

#if UNITY_EDITOR
    static class MultiCompanionTestRegistration
    {
        [UnityEditor.InitializeOnLoadMethod]
        static void Register()
        {
            BakingUtility.AddAdditionalCompanionComponentType(typeof(MultiCompanionTestPrimary));
            BakingUtility.AddAdditionalCompanionComponentType(typeof(MultiCompanionTestSibling));
        }
    }
#endif
}
#endif
