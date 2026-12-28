using System;

using UnityEngine.VFX;

namespace UnityEditor.VFX.Auditor
{
    static class VfxAuditorAssets
    {
        public static bool TryLoad(string assetPath, out VisualEffectAsset vfxAsset)
        {
            if (!assetPath.EndsWith(VisualEffectResource.Extension, StringComparison.OrdinalIgnoreCase))
            {
                vfxAsset = null;
                return false;
            }

            vfxAsset = AssetDatabase.LoadAssetAtPath<VisualEffectAsset>(assetPath);
            return vfxAsset != null;
        }
    }
}
