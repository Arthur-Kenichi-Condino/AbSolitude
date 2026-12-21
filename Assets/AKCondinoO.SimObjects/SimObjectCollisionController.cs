using AKCondinoO.Bootstrap;
using System;
using System.Collections.Generic;
using Unity.Jobs;
using Unity.VisualScripting;
using UnityEngine;
using static AKCondinoO.SimObjects.SimObjectAnimatorMotionEventDefinition;
using static AKCondinoO.SimObjects.SimObjectCollisionVolumeDefinition;
using static AKCondinoO.SimObjects.SimObjectPhysics;
namespace AKCondinoO.SimObjects{
    internal class SimObjectCollisionController:MonoBehaviour{
     internal const string collisionGroupPhysicalDefault="Physical.Default";
     internal const string collisionVolumeDefault="Default";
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
        internal void OnShutdown(){
         OnOverlapTestsEnd(true);
        }
     internal bool findingOverlaps;
        internal void OnValidateTransform(){
         DoOverlapTests();
        }
        internal void OnUpdate(){
         if(findingOverlaps){
          DoingOverlapTests();
         }
        }
     readonly Dictionary<Collider,OverlapTest>overlapTests=new();
        internal class OverlapTest{
         internal bool running=false;
         internal TransformSnapshot colliderSnapshot;
         internal Collider[]overlaps=new Collider[0];
         internal readonly Dictionary<int,TransformSnapshot>overlapCandidates=new();
         internal readonly Dictionary<int,bool>overlapResults=new();
         internal readonly HashSet<int>currentCandidates=new();
         internal readonly List<int>staleCandidates=new();
         internal readonly Dictionary<int,OverlapNonAllocNarrowphaseNonConvexMeshJob>jobs=new();
         internal readonly List<int>jobKeys=new();
         internal int runningJobs;
        }
     internal bool hasOverlaps;
        void DoOverlapTests(){
         var manager=SimObjectManager.singleton;
         var physics=manager.physicsManager;
         if(findingOverlaps){
          return;
         }
         findingOverlaps=true;
         hasOverlaps=false;
         if(TryGetCollisionGroup(collisionGroupPhysicalDefault,null,getVolumes)){
          bool anyAsync=false;
          foreach(var kvp in getVolumes){
           var volume=kvp.Value;
           var collider=volume.collider;
           foreach(var colliderComponent in collider){
            if(!overlapTests.TryGetValue(colliderComponent,out var overlapTest)){
             overlapTests.Add(colliderComponent,overlapTest=new());
             overlapTest.colliderSnapshot=new(colliderComponent.transform);
            }else if(overlapTest.colliderSnapshot.HasChanged(colliderComponent.transform)){
             overlapTest.colliderSnapshot=new(colliderComponent.transform);
             overlapTest.overlapResults.Clear();
            }
            overlapTest.running=true;
            int potentialOverlapsCount=physics.OverlapNonAllocBroadphase(
             colliderComponent,
             collider,
             physics.terrainLayerMask,
             ref overlapTest.overlaps,
             overlapTest.overlapCandidates,
             overlapTest.overlapResults,
             overlapTest.currentCandidates,
             overlapTest.staleCandidates,
             VolumeCategory.Physical,
             out bool bufferSaturated,
             true
            );
            if(bufferSaturated){
             Logs.Warning("'bufferSaturated'");
             overlapTest.running=false;
             hasOverlaps=true;
             goto _End;
            }
            if(potentialOverlapsCount>0){
             Logs.Debug(()=>"'OverlapNonAllocBroadphase':'has potential overlaps':"+potentialOverlapsCount);
             int penetrationsCount=physics.OverlapNonAllocNarrowphase(
              overlapTest.jobs,
              colliderComponent,
              overlapTest.overlaps,
              potentialOverlapsCount,
              overlapTest.overlapCandidates,
              overlapTest.overlapResults,
              out bool colliderAnySync,
              out bool colliderAnyAsync
             );
             if(penetrationsCount>0){
              if(colliderAnySync){
               overlapTest.running=false;
               hasOverlaps=true;
               goto _End;
              }
              anyAsync|=colliderAnyAsync;
             }
            }
           }
          }
          _End:{
           if(hasOverlaps||!anyAsync){
            OnOverlapTestsEnd(true);
           }
          }
         }else{
          OnOverlapTestsEnd(true);
         }
        }
     internal readonly List<OverlapNonAllocNarrowphaseNonConvexMeshJob>narrowphaseJobsRunning=new();
        void DoingOverlapTests(){
         bool anyRunning=false;
         if(narrowphaseJobsRunning.Count<=0){
          foreach(var kvp1 in overlapTests){
           var overlapTest=kvp1.Value;
           if(!overlapTest.running)
            continue;
           bool anyJobRunning=false;
           overlapTest.jobKeys.AddRange(overlapTest.jobs.Keys);
           for(int i=0;i<overlapTest.jobKeys.Count;++i){
            int key=overlapTest.jobKeys[i];
            var job=overlapTest.jobs[key];
            if(!hasOverlaps&&job.pending&&!job.scheduled){
             Logs.Debug(()=>"'schedule job'");
             job.handle=job.jobRuntime.Schedule();
             job.pending=false;
             job.scheduled=true;
            }
            if(job.scheduled){
             if(job.handle.IsCompleted){
              Logs.Debug(()=>"'job done'");
              job.handle.Complete();
              bool isPenetrating=job.nativeData.result.Value;
              overlapTest.overlapResults[job.candidateInstanceId]=isPenetrating;
              job.scheduled=false;
              if(isPenetrating){
               hasOverlaps=true;
              }
             }else{
              job.overlapTest=overlapTest;
              narrowphaseJobsRunning.Add(job);
              ++overlapTest.runningJobs;
              anyJobRunning=true;
             }
            }
           }
           overlapTest.jobKeys.Clear();
           if(!anyJobRunning){
            overlapTest.running=false;
           }
           anyRunning|=overlapTest.running;
          }
         }else{
          for(int i=narrowphaseJobsRunning.Count-1;i>=0;--i){
           var job=narrowphaseJobsRunning[i];
           if(job.scheduled&&job.handle.IsCompleted){
            Logs.Debug(()=>"'job done'");
            job.handle.Complete();
            bool isPenetrating=job.nativeData.result.Value;
            job.scheduled=false;
            --job.overlapTest.runningJobs;
            job.overlapTest.running=job.overlapTest.runningJobs>0;
            if(isPenetrating){
             hasOverlaps=true;
            }
            job.overlapTest.overlapResults[job.candidateInstanceId]=isPenetrating;
            narrowphaseJobsRunning.RemoveAt(i);
           }else{
            anyRunning=true;
           }
          }
         }
         if(!anyRunning&&narrowphaseJobsRunning.Count<=0){
          OnOverlapTestsEnd(false);
         }
        }
        //  Dar disposes e tentar mais uma vez pra garantir que mudanças não
        // causaram novo overlap enquanto os testes estavam sendo executados
        void OnOverlapTestsEnd(bool fromSynchronous){
         var manager=SimObjectManager.singleton;
         var physics=manager.physicsManager;
         findingOverlaps=false;
         foreach(var kvp in overlapTests){
          var overlapTest=kvp.Value;
          if(fromSynchronous){
           physics.ClearOverlapResults(
            overlapTest.overlapCandidates,
            overlapTest.overlapResults,
            overlapTest.currentCandidates,
            overlapTest.staleCandidates
           );
          }
          overlapTest.running=false;
          overlapTest.jobKeys.AddRange(overlapTest.jobs.Keys);
          for(int i=0;i<overlapTest.jobKeys.Count;++i){
           int key=overlapTest.jobKeys[i];
           var job=overlapTest.jobs[key];
           OverlapNonAllocNarrowphaseNonConvexMeshJob.pool.Return(job);
           overlapTest.jobs.Remove(key);
          }
          overlapTest.jobKeys.Clear();
          overlapTest.runningJobs=0;
         }
         narrowphaseJobsRunning.Clear();
         Logs.Debug(()=>"hasOverlaps:"+hasOverlaps);
         if(!fromSynchronous){
          DoOverlapTests();
         }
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
     readonly List<KeyValuePair<string,SimObjectCollisionVolume>>getVolumes=new();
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