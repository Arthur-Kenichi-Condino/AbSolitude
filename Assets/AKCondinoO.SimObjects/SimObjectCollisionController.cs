using UnityEngine;
namespace AKCondinoO.SimObjects{
    internal class SimObjectCollisionController:MonoBehaviour{
    }
    internal class SimObjectCollisionVolume{
     internal string groupId="Physical.Base";
     internal string volumeId="Base";
     internal Collider collider;
     internal string anchorId;
     internal Transform anchor;
     internal VolumeCategory category=VolumeCategory.Physical;
     internal bool isActive;
        internal enum VolumeCategory{
         Physical,Hitbox,Hurtbox,Interaction,
        }
    }
}