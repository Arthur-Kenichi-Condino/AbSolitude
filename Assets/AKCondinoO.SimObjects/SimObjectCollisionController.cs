using AKCondinoO.Bootstrap;
using AKCondinoO.World;
using System;
using System.Collections.Generic;
using Unity.Jobs;
using Unity.VisualScripting;
using UnityEngine;
using static AKCondinoO.SimObjects.SimObjectCollisionController.Overlappings;
using static AKCondinoO.SimObjects.SimObjectCollisionVolumeDefinition;
namespace AKCondinoO.SimObjects{
    internal partial class SimObjectCollisionController:MonoBehaviour{
     internal const string collisionGroupPhysicalDefault="Physical.Default";
     internal const string collisionVolumeDefault="Default";
     [SerializeField]internal SimObjectCollisionConfiguration simObjectCollisionConfiguration;
     internal Overlappings overlappings;
     internal SimObject simObject;
     internal SimObjectCollisionVolume[]volumes=new SimObjectCollisionVolume[0];
        internal void Build(SimObject simObject){
         overlappings=new(this);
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
               collider.AddComponent<SimObjectReferenceComponent>().simObject=simObject;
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
            if(!volumesById.TryGetValue(volume.groupId,out var groupVolumes)){
             volumesById.Add(volume.groupId,groupVolumes=new());
            }
            if(groupVolumes.ContainsKey(volume.volumeId)){
             Logs.Warning($"volumeId already exists:{volume.volumeId}");
            }else{
             groupVolumes.Add(volume.volumeId,volume);
            }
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
        internal void OnSetupCollisionVolumeDefault(){
         foreach(var kvp in volumesById){
          var groupId=kvp.Key;
          if(groupId!=SimObjectCollisionController.collisionGroupPhysicalDefault){
           TryActivateCollisionGroup(groupId,null,false);
          }
         }
         TryActivateCollisionGroup(
          SimObjectCollisionController.collisionGroupPhysicalDefault,
          null,
          true
         );
        }
     readonly List<KeyValuePair<string,SimObjectCollisionVolume>>getVolumes=new();
        internal void OnShutdown(){
         overlappings.OnShutdown();
        }
        internal bool OnValidateTransform(){
         if(simObject.IsSimActor()){
          return true;
         }
         var spatialMap=WorldSimObjectSpatialMap.singleton;
         spatialMap.RegisterPotentialSimObject(simObject);
         overlappings.QueryRequest(false);
         return false;
        }
        internal void OnUpdate(){
         overlappings.OnUpdate();
        }
        internal bool ProcessQueryAnyOverlaps(bool hasOverlaps,HashSet<Collider>anyOverlaps,bool bufferSaturated){
         if(simObject.IsSimActor()){
          return true;
         }
         var spatialMap=WorldSimObjectSpatialMap.singleton;
         return spatialMap.TryResolvePlacement(simObject,hasOverlaps,anyOverlaps,bufferSaturated);
        }
        internal void OnOverlapping(){
         Logs.Debug(()=>"'this is overlapping':"+this,this);
        }
        internal void OnValidTransform(){
         simObject.OnTransformValidation();
        }
     internal readonly Dictionary<string,Dictionary<string,SimObjectCollisionVolume>>volumesById=new();
        internal bool TryGetCollisionGroup(string groupId,List<string>volumeIds,List<KeyValuePair<string,SimObjectCollisionVolume>>volumes){
         volumes.Clear();
         if(!volumesById.TryGetValue(groupId,out var groupVolumes)){
          return false;
         }
         if(volumeIds==null||volumeIds.Count==0){
          volumes.AddRange(groupVolumes);
          return true;
         }
         foreach(var kvp in groupVolumes){
          if(volumeIds.Contains(kvp.Key)){
           volumes.Add(kvp);
          }
         }
         return true;
        }
        internal bool TryActivateCollisionGroup(string groupId,List<string>volumeIds,bool activate){
         if(!TryGetCollisionGroup(groupId,null,getVolumes)){
          return false;
         }
         foreach(var kvp in getVolumes){
          if(volumeIds==null||volumeIds.Count==0||volumeIds.Contains(kvp.Key)){
           kvp.Value.isActive=activate;
          }
         }
         return true;
        }
     readonly HashSet<string>enableGroupIds=new();
     readonly HashSet<string>disableGroupIds=new();
        internal void OnAnimationEvent(
         List<SimObjectAnimatorCollisionGroupEvent>collisionGroupEvents
        ){
         bool setOtherGroupsDisabled=false;
         for(int i=0;i<collisionGroupEvents.Count;i++){
          var collisionGroupEvent=collisionGroupEvents[i];
          Logs.Debug(()=>$"OnAnimationEvent:{collisionGroupEvent.groupId}");
          setOtherGroupsDisabled|=collisionGroupEvent.setOtherGroupsDisabled;
          if(collisionGroupEvent.setEnabled){
           enableGroupIds.Add(collisionGroupEvent.groupId);
           TryActivateCollisionGroup(collisionGroupEvent.groupId,collisionGroupEvent.volumeIds,true);
          }else{
           disableGroupIds.Add(collisionGroupEvent.groupId);
           TryActivateCollisionGroup(collisionGroupEvent.groupId,collisionGroupEvent.volumeIds,false);
          }
         }
         if(setOtherGroupsDisabled){
          foreach(var kvp in volumesById){
           var groupId=kvp.Key;
           if(!enableGroupIds.Contains(groupId)&&!disableGroupIds.Contains(groupId)){
            TryActivateCollisionGroup(groupId,null,false);
           }
          }
         }
         enableGroupIds.Clear();
         disableGroupIds.Clear();
        }
    }
    internal class SimObjectCollisionVolume{
     internal string groupId=SimObjectCollisionController.collisionGroupPhysicalDefault;
     internal string volumeId=SimObjectCollisionController.collisionVolumeDefault;
     internal Collider[]collider=new Collider[0];
     internal string anchorId;
     internal Transform anchor;
     internal VolumeCategory category=VolumeCategory.Physical;
     bool isActiveValue;
     internal bool isActive{
      get=>isActiveValue;
      set{
       isActiveValue=value;
       for(int i=0;i<collider.Length;i++){
        var c=collider[i];
        if(c!=null){
         c.enabled=value;
        }
       }
      }
     }
    }
}