using System;
using System.Collections.Generic;
using UnityEngine;
namespace AKCondinoO.SimObjects{
    [CreateAssetMenu(
     fileName="SimObjectSkeletonDefinition",
     menuName="AKCondinoO/SimObjects/Skeleton Definition"
    )]
    internal class SimObjectSkeletonDefinition:ScriptableObject{
     [SerializeField]internal SimObjectSkeletonAnchorDefinition rootAnchorDefinition;
     [SerializeField]internal List<SimObjectSkeletonAnchorDefinition>anchorDefinitions=new();
    }
    [Serializable]internal sealed class SimObjectSkeletonAnchorDefinition{
     [SerializeField]internal string id;
     [SerializeField]internal string[]pathCanBeAnyOf;
     [SerializeField]internal bool required=true;
    }
}