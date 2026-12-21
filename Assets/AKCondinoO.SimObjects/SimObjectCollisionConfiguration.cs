using System.Collections.Generic;
using UnityEngine;
namespace AKCondinoO.SimObjects{
    [CreateAssetMenu(
     fileName="SimObjectCollisionConfiguration",
     menuName="AKCondinoO/SimObjects/CollisionConfiguration"
    )]
    internal class SimObjectCollisionConfiguration:ScriptableObject{
     public List<SimObjectCollisionVolumeDefinition>volumes=new();
    }
}