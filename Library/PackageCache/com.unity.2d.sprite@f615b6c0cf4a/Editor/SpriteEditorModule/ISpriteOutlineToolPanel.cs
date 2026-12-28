using System;

namespace UnityEditor.U2D.Sprites
{
    // The contract a sprite outline module uses to drive its tool overlay panel.
    // It lets a module swap in a different panel implementation (for example the physics-specific panel) without changing how the module wires events and pushes values.
    internal interface ISpriteOutlineToolPanel
    {
        // Raised when the user asks to generate. The bool is the legacy force-generate flag; scope-aware panels may ignore it and expose their own scope instead.
        event Action<bool> onGenerateOutline;

        // Raised when the alpha-tolerance control changes.
        event Action<int> onAlphaToleranceChanged;

        // Raised when the outline-detail control changes.
        event Action<float> onOutlineDetailChanged;

        // Raised when the user copies the selected sprite's outline.
        event Action onCopy;

        // Raised when the user pastes the copied outline onto the selected sprite.
        event Action onPaste;

        // Raised when the user pastes the copied outline onto every sprite.
        event Action onPasteAll;

        // Raised when the user pastes from the alternate source onto the selected sprite.
        event Action onPasteAlternate;

        // Raised when the user pastes from the alternate source onto every sprite.
        event Action onPasteAlternateAll;

        // Whether generated points snap to the nearest pixel.
        bool snapOn { get; set; }

        // The current outline-detail value shown by the panel.
        float outlineDetail { get; set; }

        // The current alpha-tolerance value shown by the panel.
        int alphaTolerance { get; set; }

        // Whether the generated geometry initializes weights automatically.
        bool optimizeOutline { get; set; }

        // Updates the panel for the current selection state (enables selection-only actions, adjusts the generate control).
        void SetPanelMode(bool hasSelection);
    }
}
