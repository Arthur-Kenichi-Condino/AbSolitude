using AKCondinoO.World;
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEngine;
using static AKCondinoO.SimObjects.SimObjectCollisionController.Overlappings;
using static AKCondinoO.SimObjects.SimObjectCollisionVolumeDefinition;
using static AKCondinoO.SimObjects.SimObjectPhysics.OverlappingQueries.OverlapNonConvexMeshJob;
using static AKCondinoO.Utilities.MeshHelper;
namespace AKCondinoO.SimObjects{
    internal partial class SimObjectPhysics{
     internal readonly OverlappingQueries overlappingQueries;
        internal partial class OverlappingQueries{
         internal readonly SimObjectPhysics physics;
            internal OverlappingQueries(SimObjectPhysics simObjectPhysics){
             physics=simObjectPhysics;
            }
            internal void OnShutdown(){
             while(narrowphaseJobsQueued.Count>0){
              narrowphaseJobsQueued.Dequeue();
             }
             narrowphaseJobsQueuedSet.Clear();
             narrowphaseJobsRunning.Clear();
             narrowphaseJobsDone.Clear();
             while(jobsToReturn.Count>0){
              var job=jobsToReturn.First();
              jobsToReturn.Remove(job);
              ReturnJobNow(job);
             }
             jobsToReturn.Clear();
            }
         internal int queuedNarrowphaseJobsSoftLimit=>8;
         internal int maxConcurrentNarrowphaseJobs=>8;
         readonly HashSet<OverlapNonConvexMeshJob>ownedJobs=new();
         readonly Queue<OverlapNonConvexMeshJob>narrowphaseJobsQueued=new();
         readonly HashSet<OverlapNonConvexMeshJob>narrowphaseJobsQueuedSet=new();
         internal int queuedCount=>narrowphaseJobsQueued.Count;
         internal readonly HashSet<OverlapNonConvexMeshJob>narrowphaseJobsRunning=new();
         internal readonly List<OverlapNonConvexMeshJob>narrowphaseJobsDone=new();
            internal void JobRunner(){
             //Logs.Debug(()=>"narrowphaseJobsQueued:"+narrowphaseJobsQueued.Count);
             //  1. Coletar Jobs concluídos sem modificar o HashSet durante o foreach.
             foreach(var job in narrowphaseJobsRunning){
              if(job.handle.IsCompleted)
               narrowphaseJobsDone.Add(job);
             }
             //  2. Processar resultados.
             for(int i=0;i<narrowphaseJobsDone.Count;++i){
              var job=narrowphaseJobsDone[i];
              narrowphaseJobsRunning.Remove(job);
              job.handle.Complete();
              var controller=job.query.controller;
              controller.overlappings.OnQueryJobDone(job);
              if(jobsToReturn.Remove(job))
               ReturnJobNow(job);
             }
             narrowphaseJobsDone.Clear();
             //  3. Preencher as vagas disponíveis.
             while(narrowphaseJobsRunning.Count<Mathf.Max(1,maxConcurrentNarrowphaseJobs)&&
                   narrowphaseJobsQueued.Count>0){
              var job=narrowphaseJobsQueued.Dequeue();
              if(!narrowphaseJobsQueuedSet.Remove(job))
               continue;
              if(jobsToReturn.Contains(job)){
               ReturnJobNow(job);
               continue;
              }
              if(!ownedJobs.Contains(job))
               continue;
              var controller=job.query.controller;
              if(!controller.overlappings.OnQueryJobDequeue(job)){
               ReturnJob(job);
               continue;
              }
              narrowphaseJobsRunning.Add(job);
             }
            }
            internal void Enqueue(OverlapNonConvexMeshJob job){
             if(!narrowphaseJobsQueuedSet.Add(job))
              return;
             narrowphaseJobsQueued.Enqueue(job);
            }
         internal readonly HashSet<OverlapNonConvexMeshJob>jobsToReturn=new();
            internal void ReturnJob(OverlapNonConvexMeshJob job){
             if(narrowphaseJobsRunning.Contains(job)||
                narrowphaseJobsQueuedSet.Contains(job)){
              jobsToReturn.Add(job);
              return;
             }
             ReturnJobNow(job);
            }
            void ReturnJobNow(OverlapNonConvexMeshJob job){
             if(!ownedJobs.Remove(job))
              return;
             jobsToReturn.Remove(job);
             if(job.query.jobs.TryGetValue(job.candidateInstanceId,out var current)&&
                ReferenceEquals(current,job))
              job.query.jobs.Remove(job.candidateInstanceId);
             OverlapNonConvexMeshJob.pool.Return(job);
            }
            internal int OverlapNonAllocBroadphase(
             Bounds worldBounds,
             Collider collider,
             Collider[]ignoredColliders,
             int ignoredLayersMask,
             OverlapQuery overlapQuery,
             VolumeCategory category,
             out bool bufferSaturated,
             bool includeInactiveSimObjects=false,
             bool growBuffer=true
            ){
             ref var broadphaseOverlaps=ref overlapQuery.broadphaseOverlaps;
             var broadphaseColliders=overlapQuery.broadphaseColliders;
             var broadphaseCandidates=overlapQuery.broadphaseCandidates;
             var overlapResults=overlapQuery.overlapResults;
             var currentCandidates=overlapQuery.currentCandidates;
             var staleCandidates=overlapQuery.staleCandidates;
             bufferSaturated=false;
             if(collider==null||(!includeInactiveSimObjects&&(!collider.enabled||!collider.gameObject.activeInHierarchy))){
              OnFail();
              return 0;
             }
             if(broadphaseCandidates==null||overlapResults==null||currentCandidates==null||staleCandidates==null){
              OnFail();
              return 0;
             }
             int layerMask=physics.GetLayerMask(category);
             layerMask&=~ignoredLayersMask;
             if(layerMask==0){
              OnFail();
              return 0;
             }
             var queryTriggerInteraction=physics.GetQueryTriggerInteraction(category);
             if(broadphaseOverlaps==null){
              OnFail();
              return 0;
             }
             if(broadphaseOverlaps.Length<=0){
              if(!growBuffer){
               bufferSaturated=true;
               OnFail();
               return 0;
              }
              Array.Resize(ref broadphaseOverlaps,8);
             }
             if(worldBounds.size==Vector3.zero){
              OnFail();
              return 0;
             }
             int count;
             do{
              count=Physics.OverlapBoxNonAlloc(
               worldBounds.center,
               worldBounds.extents,
               broadphaseOverlaps,
               Quaternion.identity,
               layerMask,
               queryTriggerInteraction
              );
              if(count<broadphaseOverlaps.Length)break;
              if(!growBuffer){
               bufferSaturated=true;
               break;
              }
              if(broadphaseOverlaps.Length>int.MaxValue/2){
               bufferSaturated=true;
               break;
              }
              Array.Resize(ref broadphaseOverlaps,broadphaseOverlaps.Length*2);
             }while(true);
             if(includeInactiveSimObjects){
              var spatialMap=WorldSimObjectSpatialMap.singleton;
              spatialMap.CollectOverlappingEntries(
               worldBounds,
               ignoredColliders,
               ignoredLayersMask,
               overlapQuery.spatialCandidates
              );
              //  adicionar aos candidates?
             }
             int overlapsCount=0;
             currentCandidates.Clear();
             bool hitTriggers=
              queryTriggerInteraction==QueryTriggerInteraction.Collide||
              (queryTriggerInteraction==QueryTriggerInteraction.UseGlobal&&
               Physics.queriesHitTriggers);
             //  1. Candidatos encontrados pelo PhysX.
             for(int i=0;i<count;++i){
              Collider other=broadphaseOverlaps[i];
              AddBroadphaseCandidate(
               other,
               collider,
               worldBounds,
               ignoredColliders,
               layerMask,
               hitTriggers,
               includeInactiveSimObjects,
               false,
               growBuffer,
               ref broadphaseOverlaps,
               ref overlapsCount,
               overlapQuery,
               currentCandidates,
               ref bufferSaturated
              );
             }
             //  2. Candidatos encontrados pelo mapa espacial.
             if(includeInactiveSimObjects){
              foreach(var entry in overlapQuery.spatialCandidates){
               if(entry.simObject==null)continue;
               var collisionController=entry.simObject.simObjectCollisionController;
               if(collisionController==null||collisionController.volumes.Length==0)
                continue;
               var colliders=collisionController.volumes[0].collider;
               if(colliders==null)continue;
               for(int i=0;i<colliders.Length;++i){
                AddBroadphaseCandidate(
                 colliders[i],
                 collider,
                 worldBounds,
                 ignoredColliders,
                 layerMask,
                 hitTriggers,
                 true,
                 true,
                 growBuffer,
                 ref broadphaseOverlaps,
                 ref overlapsCount,
                 overlapQuery,
                 currentCandidates,
                 ref bufferSaturated
                );
               }
              }
             }
             if(!bufferSaturated){
              staleCandidates.Clear();
              foreach(var kvp in broadphaseCandidates){
               if(!currentCandidates.Contains(kvp.Key))
                staleCandidates.Add(kvp.Key);
              }
              for(int i=0;i<staleCandidates.Count;++i){
               EntityId instanceId=staleCandidates[i];
               broadphaseCandidates.Remove(instanceId);
               overlapResults.Remove(instanceId);
               broadphaseColliders.Remove(instanceId);
              }
             }
             return overlapsCount;
                void OnFail(){
                 overlapQuery.ClearOverlapResults();
                }
            }
            private static void AddBroadphaseCandidate(
             Collider other,
             Collider collider,
             Bounds bounds,
             Collider[]ignoredColliders,
             int layerMask,
             bool hitTriggers,
             bool includeInactiveSimObjects,
             bool testBounds,
             bool growBuffer,
             ref Collider[]broadphaseOverlaps,
             ref int overlapsCount,
             OverlapQuery overlapQuery,
             HashSet<EntityId>currentCandidates,
             ref bool bufferSaturated
            ){
             if(other==null||other==collider)return;
             bool active=other.enabled&&other.gameObject.activeInHierarchy;
             if(!includeInactiveSimObjects&&!active)return;
             if((layerMask&(1<<other.gameObject.layer))==0)return;
             if(other.isTrigger&&!hitTriggers)return;
             if(testBounds&&active&&!other.bounds.Intersects(bounds))
              return;
             if(ignoredColliders!=null){
              for(int i=0;i<ignoredColliders.Length;++i){
               if(other==ignoredColliders[i])return;
              }
             }
             EntityId instanceId=other.GetEntityId();
             if(currentCandidates.Contains(instanceId))return;
             if(overlapsCount>=broadphaseOverlaps.Length){
              if(!growBuffer){
               bufferSaturated=true;
               return;
              }
              if(broadphaseOverlaps.Length>int.MaxValue/2){
               bufferSaturated=true;
               return;
              }
              int newSize=Math.Max(8,broadphaseOverlaps.Length*2);
              Array.Resize(ref broadphaseOverlaps,newSize);
             }
             currentCandidates.Add(instanceId);
             broadphaseOverlaps[overlapsCount++]=other;
             var broadphaseCandidates=overlapQuery.broadphaseCandidates;
             var overlapResults=overlapQuery.overlapResults;
             if(broadphaseCandidates.TryGetValue(instanceId,out var snapshot)){
              if(snapshot.HasChanged(other.transform)){
               broadphaseCandidates[instanceId]=new TransformSnapshot(other.transform);
               overlapResults.Remove(instanceId);
              }
             }else{
              broadphaseCandidates.Add(instanceId,new TransformSnapshot(other.transform));
             }
             overlapQuery.broadphaseColliders[instanceId]=other;
            }
            internal int OverlapNonAllocNarrowphase(
             OverlapQuery overlapQuery,
             Collider collider,
             int potentialOverlapsCount,
             out bool anySync,
             out bool anyAsync,
             bool includeInactiveSimObjects=false
            ){
             ref var broadphaseOverlaps=ref overlapQuery.broadphaseOverlaps;
             var broadphaseCandidates=overlapQuery.broadphaseCandidates;
             var overlapResults=overlapQuery.overlapResults;
             var jobs=overlapQuery.jobs;
             anySync=false;
             anyAsync=false;
             int penetrationsCount=0;
             for(int i=0;i<potentialOverlapsCount;++i){
              Collider other=broadphaseOverlaps[i];
              if(other==null)
               continue;
              EntityId instanceId=other.GetEntityId();
              if(overlapResults.TryGetValue(instanceId,out bool isPenetrating)){
               if(isPenetrating){
                ++penetrationsCount;
                anySync=true;
               }
               continue;
              }
              isPenetrating=Narrowphase(overlapQuery,collider,other,instanceId,broadphaseCandidates[instanceId],out var job);
              if(job!=null){
               if(jobs.TryGetValue(instanceId,out var oldJob)){
                ReturnJob(oldJob);
               }
               jobs[instanceId]=job;
              }
              bool pending=job!=null&&job.pending;
              if(pending){
               anyAsync=true;
              }
              overlapResults[instanceId]=isPenetrating&&job==null;
              if(isPenetrating){
               ++penetrationsCount;
               if(!pending){
                anySync=true;
               }
              }
             }
             return penetrationsCount;
                bool Narrowphase(
                 OverlapQuery query,
                 Collider colliderA,
                 Collider colliderB,
                 EntityId candidateInstanceId,
                 TransformSnapshot candidateSnapshot,
                 out OverlapNonConvexMeshJob job
                ){
                 job=null;
                 bool isNonConvexA=colliderA is MeshCollider meshA&&!meshA.convex;
                 bool isNonConvexB=colliderB is MeshCollider meshB&&!meshB.convex;
                 if(isNonConvexA&&isNonConvexB){
                  job=OverlapNonConvexMeshJob.pool.Rent();
                  job.query=query;
                  ownedJobs.Add(job);
                  return NarrowphaseNonConvexMesh(
                   job,
                   (MeshCollider)colliderA,
                   (MeshCollider)colliderB,
                   candidateInstanceId,
                   candidateSnapshot,
                   includeInactiveSimObjects
                  );
                 }
                 if(isNonConvexA)
                  (colliderA,colliderB)=(colliderB,colliderA);
                 return Physics.ComputePenetration(
                  colliderA,
                  colliderA.transform.position,
                  colliderA.transform.rotation,
                  colliderB,
                  colliderB.transform.position,
                  colliderB.transform.rotation,
                  out _,
                  out _
                 );
                }
            }
            bool NarrowphaseNonConvexMesh(
             OverlapNonConvexMeshJob job,
             MeshCollider meshA,
             MeshCollider meshB,
             EntityId candidateInstanceId,
             TransformSnapshot candidateSnapshot,
             bool includeInactiveSimObjects=false
            ){
             if(meshA==null||
                meshB==null||
                (!includeInactiveSimObjects&&!meshA.enabled)||
                (!includeInactiveSimObjects&&!meshB.enabled)||
                (!includeInactiveSimObjects&&!meshA.gameObject.activeInHierarchy)||
                (!includeInactiveSimObjects&&!meshB.gameObject.activeInHierarchy))
              return false;
             Mesh sharedMeshA=meshA.sharedMesh;
             Mesh sharedMeshB=meshB.sharedMesh;
             if(sharedMeshA==null||
                sharedMeshB==null)
              return false;
             var  colliderSharedData=physics.GetSharedMeshData(sharedMeshA);
             var candidateSharedData=physics.GetSharedMeshData(sharedMeshB);
             //Logs.Debug(()=>"sharedMeshDataByMesh.Count:"+sharedMeshDataByMesh.Count);
             if( colliderSharedData==null||
                candidateSharedData==null)
              return false;
             job.dirty=true;
             job. colliderSharedMeshData= colliderSharedData;
             job.candidateSharedMeshData=candidateSharedData;
             var  colliderData= colliderSharedData.properties;
             var candidateData=candidateSharedData.properties;
             var  colliderTransform=meshA.transform;
             var candidateTransform=meshB.transform;
             var nativeData=job.nativeData;
             job.candidateInstanceId=candidateInstanceId;
             job.candidateSnapshot=candidateSnapshot;
             nativeData.result=new NativeReference<bool>(Allocator.Persistent);
             nativeData.result.Value=false;
             job.jobRuntime=new JobRuntime{
              collider=new MeshPropertiesSnapshot{
               vertexCount=colliderData.vertexCount,
               indexCount=colliderData.indexCount,
               vertexStride=colliderData.vertexStride,
               positionOffset=colliderData.positionOffset,
               positionDimension=colliderData.positionDimension,
               positionFormat=colliderData.positionFormat,
               indexFormat=colliderData.indexFormat,
               localToWorld=MathUtil.ToFloat4x4(colliderTransform.localToWorldMatrix),
               worldToLocal=MathUtil.ToFloat4x4(colliderTransform.worldToLocalMatrix),
              },
              candidate=new MeshPropertiesSnapshot{
               vertexCount=candidateData.vertexCount,
               indexCount=candidateData.indexCount,
               vertexStride=candidateData.vertexStride,
               positionOffset=candidateData.positionOffset,
               positionDimension=candidateData.positionDimension,
               positionFormat=candidateData.positionFormat,
               indexFormat=candidateData.indexFormat,
               localToWorld=MathUtil.ToFloat4x4(candidateTransform.localToWorldMatrix),
               worldToLocal=MathUtil.ToFloat4x4(candidateTransform.worldToLocalMatrix),
              },
               colliderTriangles= colliderSharedData.nativeData.triangles,
              candidateTriangles=candidateSharedData.nativeData.triangles,
               colliderNodes= colliderSharedData.nativeData.nodes,
              candidateNodes=candidateSharedData.nativeData.nodes,
               colliderTriangleIndices= colliderSharedData.nativeData.triangleIndices,
              candidateTriangleIndices=candidateSharedData.nativeData.triangleIndices,
              result=job.nativeData.result,
             };
             job.pending=true;
             return true;
            }
        }
    }
}