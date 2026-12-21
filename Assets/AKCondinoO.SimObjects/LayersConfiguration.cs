using System.Collections.Generic;
using UnityEngine;
using static AKCondinoO.SimObjects.SimObjectCollisionVolumeDefinition;
namespace AKCondinoO.SimObjects{
    [CreateAssetMenu(menuName="AKCondinoO/LayersConfiguration")]
    internal class LayersConfiguration:ScriptableObject{
     [SerializeField]internal string[]terrainLayerNames;
     [SerializeField]internal LayerDefinition[]layers;
    }
    [System.Serializable]internal class LayerDefinition{
     [SerializeField]internal VolumeCategory category;
     [SerializeField]internal string[]layerNames;
     [SerializeField]internal QueryTriggerInteraction queryTriggerInteraction=QueryTriggerInteraction.Collide;
    }
}