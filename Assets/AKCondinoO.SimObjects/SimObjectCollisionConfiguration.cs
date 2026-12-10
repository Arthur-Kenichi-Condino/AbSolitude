using System.Collections.Generic;
using UnityEngine;
namespace AKCondinoO.SimObjects{
    [CreateAssetMenu(
     fileName="SimObjectCollisionConfiguration",
     menuName="AKCondinoO/SimObjects/Collision Configuration"
    )]
    internal class SimObjectCollisionConfiguration:ScriptableObject{
     public List<SimObjectCollisionVolumeDefinition>volumes=new();
    }
}