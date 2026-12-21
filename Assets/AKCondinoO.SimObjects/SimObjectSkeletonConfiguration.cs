using System;
using System.Collections.Generic;
using UnityEngine;
namespace AKCondinoO.SimObjects{
    [CreateAssetMenu(
     fileName="SimObjectSkeletonConfiguration",
     menuName="AKCondinoO/SimObjects/SkeletonConfiguration"
    )]
    internal class SimObjectSkeletonConfiguration:ScriptableObject{
     [SerializeField]internal SimObjectSkeletonDefinition simObjectSkeleton;
    }
}