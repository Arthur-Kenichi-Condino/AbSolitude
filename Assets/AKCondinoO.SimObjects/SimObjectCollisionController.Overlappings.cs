using AKCondinoO.Bootstrap;
using AKCondinoO.World;
using System;
using System.Collections.Generic;
using Unity.Jobs;
using UnityEngine;
using static AKCondinoO.SimObjects.SimObjectCollisionVolumeDefinition;
using static AKCondinoO.SimObjects.SimObjectPhysics;
using static AKCondinoO.SimObjects.SimObjectPhysics.OverlappingQueries;
namespace AKCondinoO.SimObjects{
    internal partial class SimObjectCollisionController{
        internal class Overlappings{
         internal readonly SimObjectCollisionController controller;
            internal Overlappings(SimObjectCollisionController simObjectCollisionController){
             controller=simObjectCollisionController;
            }
            internal void OnShutdown(){
             OnEndOverlapQueries(clear:true);
            }
            internal void QueryRequest(bool returnOnAnyOverlap,bool restartQueries=true){
             this.returnOnAnyOverlap=returnOnAnyOverlap;
             this.restartQueries=restartQueries;
             doOverlapQueries=true;
            }
            internal void OnUpdate(){
             if(doOverlapQueries){
              DoOverlapQueries();
             }
             if(findingOverlaps){
              DoingOverlapQueries();
             }
             if(queryCompleted){
              if(controller.ProcessQueryAnyOverlaps(hasOverlaps,anyOverlaps,bufferSaturated)){
               queryCompleted=false;
              }
             }
            }
         readonly Dictionary<Collider,OverlapQuery>overlapQueries=new();
            internal class OverlapQuery{
             internal readonly SimObjectCollisionController controller;
                internal OverlapQuery(SimObjectCollisionController simObjectCollisionController){
                 controller=simObjectCollisionController;
                }
             internal bool running=false;
             internal TransformSnapshot colliderSnapshot;
             internal readonly HashSet<SimObjectSpatialEntry>spatialCandidates=new();
             internal Collider[]broadphaseOverlaps=new Collider[0];
             internal readonly Dictionary<EntityId,Collider>broadphaseColliders=new();
             internal readonly Dictionary<EntityId,TransformSnapshot>broadphaseCandidates=new();
             internal readonly HashSet<EntityId>currentCandidates=new();
             internal readonly List<EntityId>staleCandidates=new();
             internal readonly Dictionary<EntityId,OverlapNonConvexMeshJob>jobs=new();
             internal readonly List<EntityId>jobKeys=new();
             internal int runningJobs;
             internal readonly Dictionary<EntityId,bool>overlapResults=new();
                internal void ClearOverlapResults(){
                 running=false;
                 colliderSnapshot=default;
                 spatialCandidates.Clear();
                 Array.Clear(broadphaseOverlaps,0,broadphaseOverlaps.Length);
                 broadphaseColliders.Clear();
                 broadphaseCandidates.Clear();
                 currentCandidates.Clear();
                 staleCandidates.Clear();
                 ClearJobs();
                 overlapResults.Clear();
                }
                internal void ClearJobs(){
                 var manager=SimObjectManager.singleton;
                 var physics=manager.physicsManager;
                 jobKeys.AddRange(jobs.Keys);
                 for(int i=0;i<jobKeys.Count;++i){
                  EntityId key=jobKeys[i];
                  var job=jobs[key];
                  physics.overlappingQueries.ReturnJob(job);
                  jobs.Remove(key);
                 }
                 jobKeys.Clear();
                 runningJobs=0;
                }
            }
         bool doOverlapQueries;
         bool restartQueries;
         bool returnOnAnyOverlap;
         bool findingOverlaps;
         bool enqueueJobs;
         bool hasOverlaps;
         bool bufferSaturated;
         readonly HashSet<Collider>anyOverlaps=new();
         bool queryCompleted;
            void DoOverlapQueries(){
             var manager=SimObjectManager.singleton;
             var physics=manager.physicsManager;
             if(restartQueries){
              OnEndOverlapQueries(clear:true);
              restartQueries=false;
             }
             if(findingOverlaps)
              return;
             if(queryCompleted)
              return;
             if(physics.overlappingQueries.queuedCount>=physics.overlappingQueries.queuedNarrowphaseJobsSoftLimit){
              return;
             }
             doOverlapQueries=false;
             findingOverlaps=true;
             enqueueJobs=true;
             var getVolumes=controller.getVolumes;
             if(controller.TryGetCollisionGroup(collisionGroupPhysicalDefault,null,getVolumes)){
              bool anyAsync=false;
              foreach(var kvp in getVolumes){
               var volume=kvp.Value;
               var collider=volume.collider;
               foreach(var colliderComponent in collider){
                if(!overlapQueries.TryGetValue(colliderComponent,out var overlapQuery)){
                 overlapQueries.Add(colliderComponent,overlapQuery=new(controller));
                 overlapQuery.colliderSnapshot=new(colliderComponent.transform);
                }else if(overlapQuery.colliderSnapshot.HasChanged(colliderComponent.transform)){
                 overlapQuery.colliderSnapshot=new(colliderComponent.transform);
                 overlapQuery.ClearOverlapResults();
                }
                overlapQuery.running=true;
                int potentialOverlapsCount=
                 physics.overlappingQueries.OverlapNonAllocBroadphase(
                  controller.simObject.worldBounds,
                  colliderComponent,
                  collider,
                  physics.terrainLayerMask,
                  overlapQuery,
                  VolumeCategory.Physical,
                  out bool bufferSaturated,
                  true
                 );
                this.bufferSaturated|=bufferSaturated;
                if(bufferSaturated){
                 Logs.Warning("'bufferSaturated'");
                 hasOverlaps=true;
                 goto _End;
                }
                if(potentialOverlapsCount>0){
                 Logs.Debug(()=>"'OverlapNonAllocBroadphase':'has potential overlaps':"+potentialOverlapsCount);
                 int penetrationsCount=
                  physics.overlappingQueries.OverlapNonAllocNarrowphase(
                   overlapQuery,
                   colliderComponent,
                   potentialOverlapsCount,
                   out bool colliderAnySync,
                   out bool colliderAnyAsync,
                   true
                  );
                 if(penetrationsCount>0){
                  if(colliderAnySync){
                   hasOverlaps=true;
                   if(returnOnAnyOverlap){
                    overlapQuery.running=false;
                    goto _End;
                   }
                  }
                  anyAsync|=colliderAnyAsync;
                 }
                }
               }
              }
              _End:{
               if((hasOverlaps&&returnOnAnyOverlap)||!anyAsync){
                OnEndOverlapQueries();
                queryCompleted=true;
               }
              }
             }else{
              OnEndOverlapQueries();
              queryCompleted=true;
             }
            }
         internal readonly HashSet<OverlapNonConvexMeshJob>narrowphaseJobsQueued =new();
         internal readonly HashSet<OverlapNonConvexMeshJob>narrowphaseJobsRunning=new();
         internal readonly HashSet<OverlapNonConvexMeshJob>narrowphaseJobsDone   =new();
            void DoingOverlapQueries(){
             if(queryCompleted)
              return;
             var manager=SimObjectManager.singleton;
             var physics=manager.physicsManager;
             if(enqueueJobs){
              enqueueJobs=false;
              if(!(hasOverlaps&&returnOnAnyOverlap)){
               foreach(var kvp1 in overlapQueries){
                var overlapQuery=kvp1.Value;
                if(!overlapQuery.running)
                 continue;
                bool anyJobQueued=false;
                int queuedJobsCount=0;
                overlapQuery.jobKeys.AddRange(overlapQuery.jobs.Keys);
                for(int i=0;i<overlapQuery.jobKeys.Count;++i){
                 EntityId key=overlapQuery.jobKeys[i];
                 var job=overlapQuery.jobs[key];
                 if(job.pending){
                  job.pending=false;
                  //Logs.Debug(()=>"'queue job'");
                  job.queued=true;
                  narrowphaseJobsQueued.Add(job);
                  physics.overlappingQueries.Enqueue(job);
                  ++queuedJobsCount;
                  anyJobQueued=true;
                 }
                }
                overlapQuery.runningJobs=queuedJobsCount;
                overlapQuery.jobKeys.Clear();
                if(!anyJobQueued){
                 overlapQuery.running=false;
                }
               }
              }
             }
             if((hasOverlaps&&returnOnAnyOverlap)||
              (narrowphaseJobsQueued .Count<=0&&
               narrowphaseJobsRunning.Count<=0)){
              OnEndOverlapQueries();
              queryCompleted=true;
             }
            }
            internal bool OnQueryJobDequeue(OverlapNonConvexMeshJob job){
             var manager=SimObjectManager.singleton;
             var physics=manager.physicsManager;
             if(!narrowphaseJobsQueued.Remove(job))
              return false;
             if((hasOverlaps&&returnOnAnyOverlap)){
              return false;
             }
             job.queued=false;
             //Logs.Debug(()=>"'schedule job'");
             job.scheduled=true;
             narrowphaseJobsRunning.Add(job);
             job.handle=job.jobRuntime.Schedule();
             return true;
            }
            internal bool OnQueryJobDone(OverlapNonConvexMeshJob job){
             if(!narrowphaseJobsRunning.Remove(job))
              return false;
             job.scheduled=false;
             //Logs.Debug(()=>"'job done'");
             --job.query.runningJobs;
             job.query.running=job.query.runningJobs>0;
             narrowphaseJobsDone.Add(job);
             bool isPenetrating=job.nativeData.result.Value;
             if(isPenetrating){
              hasOverlaps=true;
             }
             job.query.overlapResults[job.candidateInstanceId]=isPenetrating;
             return true;
            }
            //  Dar disposes e tentar mais uma vez pra garantir que mudanças não
            // causaram novo overlap enquanto os testes estavam sendo executados
            void OnEndOverlapQueries(bool clear=false){
             var manager=SimObjectManager.singleton;
             var physics=manager.physicsManager;
             //  Discard jobs that are running so their results are ignored:
             narrowphaseJobsQueued .Clear();
             narrowphaseJobsRunning.Clear();
             narrowphaseJobsDone   .Clear();
             findingOverlaps=false;
             enqueueJobs=false;
             queryCompleted=false;
             if(clear){
              hasOverlaps=false;
              bufferSaturated=false;
             }else{
              Logs.Debug(()=>"hasOverlaps:"+hasOverlaps,controller);
             }
             anyOverlaps.Clear();
             foreach(var kvp in overlapQueries){
              var overlapQuery=kvp.Value;
              if(clear){
               overlapQuery.ClearOverlapResults();
              }else{
               Logs.Debug(()=>"controller:"+controller,controller);
               foreach(var result in overlapQuery.overlapResults){
                if(result.Value&&
                   overlapQuery.broadphaseColliders.TryGetValue(result.Key,out var collider)&&
                   collider!=null){
                 anyOverlaps.Add(collider);
                 Logs.Debug(()=>"overlap collider:"+collider,collider);
                }
               }
               overlapQuery.ClearJobs();
              }
             }
            }
        }
    }
}