using AKCondinoO.Bootstrap;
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
             OnOverlapQueriesEnd(true);
            }
            internal void OnUpdate(){
             if(doOverlapQueries){
              DoOverlapQueries();
             }
             if(findingOverlaps){
              DoingOverlapQueries();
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
             internal Collider[]broadphaseOverlaps=new Collider[0];
             internal readonly Dictionary<int,Collider>broadphaseColliders=new();
             internal readonly Dictionary<int,TransformSnapshot>broadphaseCandidates=new();
             internal readonly HashSet<int>currentCandidates=new();
             internal readonly List<int>staleCandidates=new();
             internal readonly Dictionary<int,OverlapNonConvexMeshJob>jobs=new();
             internal readonly List<int>jobKeys=new();
             internal int runningJobs;
             internal readonly Dictionary<int,bool>overlapResults=new();
                internal void ClearOverlapResults(){
                 broadphaseColliders.Clear();
                 broadphaseCandidates.Clear();
                 currentCandidates.Clear();
                 staleCandidates.Clear();
                 overlapResults.Clear();
                }
            }
         internal bool doOverlapQueries;
         internal bool findingOverlaps;
         internal bool enqueueJobs;
         internal bool hasOverlaps;
         internal readonly HashSet<Collider>anyOverlaps=new();
            void DoOverlapQueries(){
             if(findingOverlaps){
              return;
             }
             var manager=SimObjectManager.singleton;
             var physics=manager.physicsManager;
             if(physics.overlappingQueries.queuedCount>=physics.overlappingQueries.queuedNarrowphaseJobsSoftLimit){
              return;
             }
             doOverlapQueries=false;
             findingOverlaps=true;
             enqueueJobs=true;
             hasOverlaps=false;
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
                 overlapQuery.overlapResults.Clear();
                }
                overlapQuery.running=true;
                int potentialOverlapsCount=
                 physics.overlappingQueries.OverlapNonAllocBroadphase(
                  colliderComponent,
                  collider,
                  physics.terrainLayerMask,
                  overlapQuery,
                  VolumeCategory.Physical,
                  out bool bufferSaturated,
                  true
                 );
                if(bufferSaturated){
                 Logs.Warning("'bufferSaturated'");
                 overlapQuery.running=false;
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
                   out bool colliderAnyAsync
                  );
                 if(penetrationsCount>0){
                  if(colliderAnySync){
                   overlapQuery.running=false;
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
                OnOverlapQueriesEnd(true);
               }
              }
             }else{
              OnOverlapQueriesEnd(true);
             }
            }
         internal readonly HashSet<OverlapNonConvexMeshJob>narrowphaseJobsQueued =new();
         internal readonly HashSet<OverlapNonConvexMeshJob>narrowphaseJobsRunning=new();
         internal readonly HashSet<OverlapNonConvexMeshJob>narrowphaseJobsDone   =new();
            void DoingOverlapQueries(){
             var manager=SimObjectManager.singleton;
             var physics=manager.physicsManager;
             if(enqueueJobs){
              enqueueJobs=false;
              if(!hasOverlaps){
               foreach(var kvp1 in overlapQueries){
                var overlapQuery=kvp1.Value;
                if(!overlapQuery.running)
                 continue;
                bool anyJobQueued=false;
                overlapQuery.jobKeys.AddRange(overlapQuery.jobs.Keys);
                for(int i=0;i<overlapQuery.jobKeys.Count;++i){
                 int key=overlapQuery.jobKeys[i];
                 var job=overlapQuery.jobs[key];
                 if(job.pending){
                  job.pending=false;
                  //Logs.Debug(()=>"'queue job'");
                  job.queued=true;
                  narrowphaseJobsQueued.Add(job);
                  physics.overlappingQueries.Enqueue(job);
                  anyJobQueued=true;
                 }
                }
                overlapQuery.jobKeys.Clear();
                if(!anyJobQueued){
                 overlapQuery.running=false;
                }
               }
              }
             }
             if(hasOverlaps||
              (narrowphaseJobsQueued .Count<=0&&
               narrowphaseJobsRunning.Count<=0)){
              OnOverlapQueriesEnd(false);
             }
            }
            internal bool OnQueryJobDequeue(OverlapNonConvexMeshJob job){
             var manager=SimObjectManager.singleton;
             var physics=manager.physicsManager;
             if(!narrowphaseJobsQueued.Remove(job))
              return false;
             if(hasOverlaps){
              return false;
             }
             job.queued=false;
             //Logs.Debug(()=>"'schedule job'");
             job.scheduled=true;
             ++job.query.runningJobs;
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
            void OnOverlapQueriesEnd(bool fromSynchronous){
             var manager=SimObjectManager.singleton;
             var physics=manager.physicsManager;
             findingOverlaps=false;
             anyOverlaps.Clear();
             Logs.Debug(()=>"hasOverlaps:"+hasOverlaps,controller);
             foreach(var kvp in overlapQueries){
              var overlapQuery=kvp.Value;
              Logs.Debug(()=>"this:"+controller,controller);
              foreach(var result in overlapQuery.overlapResults){
               if(result.Value&&
                  overlapQuery.broadphaseColliders.TryGetValue(result.Key,out var collider)&&
                  collider!=null){
                anyOverlaps.Add(collider);
                Logs.Debug(()=>"overlap collider:"+collider,collider);
               }
              }
              if(fromSynchronous){
               overlapQuery.ClearOverlapResults();
              }
              overlapQuery.running=false;
              overlapQuery.jobKeys.AddRange(overlapQuery.jobs.Keys);
              for(int i=0;i<overlapQuery.jobKeys.Count;++i){
               int key=overlapQuery.jobKeys[i];
               var job=overlapQuery.jobs[key];
               physics.overlappingQueries.ReturnJob(job);
               overlapQuery.jobs.Remove(key);
              }
              overlapQuery.jobKeys.Clear();
              overlapQuery.runningJobs=0;
             }
             narrowphaseJobsQueued .Clear();
             narrowphaseJobsRunning.Clear();
             narrowphaseJobsDone   .Clear();
             if(!fromSynchronous){
              doOverlapQueries=true;
              DoOverlapQueries();
             }
            }
        }
    }
}