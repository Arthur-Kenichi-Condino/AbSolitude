using System;
using System.Collections.Generic;
using UnityEngine;
namespace AKCondinoO.SimObjects{
    [Serializable]internal sealed class SimObjectCollisionVolumeDefinition{
     [SerializeField]internal string volumeId;
     [SerializeField]internal string groupId;
     [SerializeField]internal string anchorId;
     [SerializeField]internal VolumeCategory category;
     [SerializeField]internal Vector3 localPosition;
     [SerializeField]internal Vector3 localEulerAngles;
     [SerializeField]internal Vector3 localScale=Vector3.one;
     [SerializeField]internal bool isTrigger;
     [SerializeField]internal SimObjectCollisionShape[]shapes;
        internal enum VolumeCategory{
         Physical,Hitbox,Hurtbox,Interaction,
        }
    }
    [Serializable]internal sealed class SimObjectCollisionShape{
     [SerializeField]internal Vector3 center;
     [SerializeField]internal Vector3 size;
     [SerializeField]internal Type type;
        internal enum Type{
         Box,
        }
    }
    [Serializable]internal class SimObjectAnimatorCollisionGroupEvent{
     [SerializeField]internal string groupId;
     [SerializeField]internal List<string>volumeIds;
     [SerializeField]internal bool setEnabled;
     [SerializeField]internal bool setOtherGroupsDisabled=true;
    }
}