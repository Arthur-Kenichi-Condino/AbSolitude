using AKCondinoO.Bootstrap;
using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using static AKCondinoO.SimObjects.SimObjectCollisionVolumeDefinition;
namespace AKCondinoO.SimObjects{
    internal class SimObjectCollisionController:MonoBehaviour{
     [SerializeField]internal SimObjectCollisionConfiguration simObjectCollisionConfiguration;
     internal SimObject simObject;
     internal SimObjectCollisionVolume[]volumes=new SimObjectCollisionVolume[0];
        internal void Build(SimObject simObject){
         this.simObject=simObject;
         var skeleton=simObject.simObjectSkeleton;
         var armature=simObject.armature;
         if(simObjectCollisionConfiguration==null){
          Array.Resize(ref volumes,1);
          return;
         }
         Array.Resize(ref volumes,simObjectCollisionConfiguration.volumes.Count+1);
         int i=1;
         foreach(var volumeDefinition in simObjectCollisionConfiguration.volumes){
          try{
           var anchorId=volumeDefinition.anchorId;
           if(!skeleton.anchorsById.TryGetValue(anchorId,out var anchor)){
            Logs.Error($"collision anchor not found:{anchorId}");
            continue;
           }
           var volume=new SimObjectCollisionVolume{
            volumeId=volumeDefinition.volumeId,
            groupId=volumeDefinition.groupId,
            anchorId=anchorId,
            anchor=anchor,
            category=volumeDefinition.category,
            isActive=true
           };
           var volumeObject=new GameObject(
            $"CollisionVolume.{volume.volumeId}"
           );
           volumeObject.transform.SetParent(anchor,false);
           volumeObject.transform.localPosition   =volumeDefinition.localPosition;
           volumeObject.transform.localEulerAngles=volumeDefinition.localEulerAngles;
           volumeObject.transform.localScale      =volumeDefinition.localScale;
           Array.Resize(ref volume.collider,volumeDefinition.shapes.Length);
           int j=0;
           foreach(var shape in volumeDefinition.shapes){
            try{
             Logs.Debug(()=>"anchorId:"+anchorId+";shape.type:"+shape.type);
             switch(shape.type){
              case SimObjectCollisionShape.Type.Box:{
               var collider=volumeObject.AddComponent<BoxCollider>();
               collider.center=shape.center;
               collider.size=shape.size;
               collider.isTrigger=volumeDefinition.isTrigger;
               volume.collider[j]=collider;
               break;
              }
             }
            }catch{
             throw;
            }finally{
             j++;
            }
           }
           if(volume.collider.Length>0&&
            Array.Exists(volume.collider,c=>c!=null)){
            volumes[i]=volume;
           }else{
            Destroy(volumeObject);
           }
          }catch{
           throw;
          }finally{
           i++;
          }
         }
        }
     internal readonly Dictionary<string,List<SimObjectCollisionVolume>>volumesById=new();
        internal bool TryActivateCollisionGroup(string groupId){
         return false;
        }
    }
    internal class SimObjectCollisionVolume{
     internal string groupId="Physical.Base";
     internal string volumeId="Base";
     internal Collider[]collider=new Collider[0];
     internal string anchorId;
     internal Transform anchor;
     internal VolumeCategory category=VolumeCategory.Physical;
     internal bool isActive;
    }
}