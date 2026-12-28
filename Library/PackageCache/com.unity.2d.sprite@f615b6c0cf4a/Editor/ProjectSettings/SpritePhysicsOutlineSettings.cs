using System;

using UnityEngine;

namespace UnityEditor.U2D.Sprites
{
    // Project-wide, committed choice of which physics-outline generation algorithm the Sprite Editor uses.
    // Stored under ProjectSettings so the choice travels with the project through source control and is shared across a team.
    [FilePath("ProjectSettings/SpritePhysicsOutlineSettings.asset", FilePathAttribute.Location.ProjectFolder)]
    internal class SpritePhysicsOutlineSettings : ScriptableSingleton<SpritePhysicsOutlineSettings>
    {
        // Default outline detail, in the 0..1 range, applied to a sprite that has no saved physics-outline detail.
        // The new algorithm lowers it to the detail limit for the sprite's Pixels Per Unit when physics cannot use that much detail.
        // 0.85 keeps most of the sub-pixel edge, which testing preferred.
        internal const float kDefaultOutlineDetail = 0.85f;

        // Default alpha tolerance, in the 0..254 range, applied when no per-user physics-outline tolerance is saved.
        // 128 sits at the middle of the anti-aliased alpha ramp, where the visible edge reads.
        internal const int kDefaultAlphaTolerance = 128;

        [SerializeField]
        private bool m_UseLegacyAlgorithm;

        // When true, the Sprite Editor generates physics outlines with the legacy algorithm.
        // Defaults to false so projects use the improved sub-pixel algorithm on the next regenerate.
        // Existing stored outlines are untouched until they are explicitly regenerated.
        public bool useLegacyAlgorithm
        {
            get => m_UseLegacyAlgorithm;
            set
            {
                if (m_UseLegacyAlgorithm == value)
                    return;

                m_UseLegacyAlgorithm = value;
                Save(true);
                useLegacyAlgorithmChanged?.Invoke();
            }
        }

        // Raised when the algorithm choice changes, so an open Sprite Editor can refresh what depends on it.
        internal static event Action useLegacyAlgorithmChanged;
    }
}
