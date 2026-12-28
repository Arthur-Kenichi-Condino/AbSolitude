#if !UNITY_DISABLE_MANAGED_COMPONENTS
using UnityEngine;

[assembly: Unity.Entities.RegisterGenericComponentType(typeof(Unity.Entities.CompanionComponent<Unity.Entities.Tests.MultiCompanionTestSibling>))]

namespace Unity.Entities.Tests
{
    // Sibling authoring MonoBehaviour co-baked with MultiCompanionTestPrimary. No baker of its own —
    // it is picked up by MultiCompanionTestBaker via GetComponent<MultiCompanionTestSibling>() so
    // both companions land on the same entity.
    [AddComponentMenu("")]
    public class MultiCompanionTestSibling : MonoBehaviour
    {
        public int Value;
    }
}
#endif
