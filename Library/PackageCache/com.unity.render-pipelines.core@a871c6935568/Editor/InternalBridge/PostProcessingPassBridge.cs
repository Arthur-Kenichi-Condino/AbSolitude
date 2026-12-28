using UnityEngine.UIElements;

namespace UnityEditor.Rendering
{
    static class PostProcessingPassBridge
    {
        internal static void SetReadMargins(ref PostProcessingPass pass, PostProcessingMargins readMargins)
            => pass.readMargins = readMargins;
    }
}
