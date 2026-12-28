using System;

namespace UnityEngine.Rendering
{
    static class SortingLayerBridge
    {
        internal static event Action layerChanged
        {
            add => SortingLayer.onLayerChanged += value;
            remove => SortingLayer.onLayerChanged -= value;
        }
    }
}
