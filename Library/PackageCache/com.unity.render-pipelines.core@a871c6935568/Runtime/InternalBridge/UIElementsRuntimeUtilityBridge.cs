#if ENABLE_UIELEMENTS_MODULE
using UnityEngine.UIElements;

namespace UnityEngine.Rendering
{
    static class UIElementsRuntimeUtilityBridge
    {
        internal static bool AnyOverlayPanelHasBackdropFilter()
            => UIElementsRuntimeUtility.AnyOverlayPanelHasBackdropFilter();
    }
}
#endif
