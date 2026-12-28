#if ENABLE_WINDOW_ABSTRACTION && PLATFORM_SUPPORTS_PER_WINDOW_TRANSPARENCY && !UNITY_EDITOR
using UnityEngine.Windowing;

namespace UnityEngine.Rendering
{
    static class WindowingTransparencyBridge
    {
        internal static bool IsGameWindowTransparent(int displayIndex)
            => WindowingTransparency.IsGameWindowTransparent(displayIndex);
    }
}
#endif
