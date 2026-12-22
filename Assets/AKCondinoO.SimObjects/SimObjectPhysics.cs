using AKCondinoO.Bootstrap;
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using static AKCondinoO.SimObjects.SimObjectCollisionController;
using static AKCondinoO.SimObjects.SimObjectCollisionVolumeDefinition;
using static AKCondinoO.SimObjects.SimObjectPhysics.OverlapNonAllocNarrowphaseNonConvexMeshJob;
using static AKCondinoO.SimObjects.SimObjectPhysics.OverlapNonAllocNarrowphaseNonConvexMeshJob.MeshData;
namespace AKCondinoO.SimObjects{
    internal partial class SimObjectPhysics{
     internal SimObjectManager manager;
     internal readonly Dictionary<VolumeCategory,CategoryPhysicsSettings>settingsByCategory=new();
        internal int terrainLayerMask;
        internal struct CategoryPhysicsSettings{
         internal int layerMask;
         internal QueryTriggerInteraction queryTriggerInteraction;
        }
        internal SimObjectPhysics(SimObjectManager simObjectManager){
         manager=simObjectManager;
         terrainLayerMask=0;
         foreach(var layerName in manager.layersConfiguration.terrainLayerNames){
          int layer=LayerMask.NameToLayer(layerName);
          if(layer<0){
           Logs.Error($"Unity layer not found:{layerName}");
           continue;
          }
          terrainLayerMask|=1<<layer;
         }
         foreach(var layerDefinition in manager.layersConfiguration.layers){
          int layerMask=0;
          foreach(var layerName in layerDefinition.layerNames){
           int layer=LayerMask.NameToLayer(layerName);
           if(layer<0){
            Logs.Error($"Unity layer not found:{layerName}");
            continue;
           }
           layerMask|=1<<layer;
          }
          settingsByCategory[layerDefinition.category]=new CategoryPhysicsSettings{
           layerMask=layerMask,
           queryTriggerInteraction=layerDefinition.queryTriggerInteraction
          };
         }
        }
        internal int GetLayerMask(VolumeCategory category){
         return settingsByCategory.TryGetValue(category,out var categoryPhysicsSettings)?categoryPhysicsSettings.layerMask:0;
        }
        internal QueryTriggerInteraction GetQueryTriggerInteraction(VolumeCategory category){
         return settingsByCategory.TryGetValue(category,out var categoryPhysicsSettings)?categoryPhysicsSettings.queryTriggerInteraction:QueryTriggerInteraction.Ignore;
        }
        internal struct TransformSnapshot{
         internal Matrix4x4 localToWorldMatrix;
         internal TransformSnapshot(Transform transform){
          localToWorldMatrix=transform.localToWorldMatrix;
         }
         internal bool HasChanged(Transform transform){
          return !localToWorldMatrix.Equals(transform.localToWorldMatrix);
         }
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
         foreach(var pair in sharedMeshDataByMesh)
          pair.Value.Dispose();
         sharedMeshDataByMesh.Clear();
        }
        internal void OnManualUpdate(){
         JobRunner();
        }
     internal int queuedNarrowphaseJobsSoftLimit=>8;
     internal int maxConcurrentNarrowphaseJobs=>8;
     readonly HashSet<OverlapNonAllocNarrowphaseNonConvexMeshJob>ownedJobs=new();
     readonly Queue<OverlapNonAllocNarrowphaseNonConvexMeshJob>narrowphaseJobsQueued=new();
     readonly HashSet<OverlapNonAllocNarrowphaseNonConvexMeshJob>narrowphaseJobsQueuedSet=new();
     internal int queuedCount=>narrowphaseJobsQueued.Count;
     internal readonly HashSet<OverlapNonAllocNarrowphaseNonConvexMeshJob>narrowphaseJobsRunning=new();
     internal readonly List<OverlapNonAllocNarrowphaseNonConvexMeshJob>narrowphaseJobsDone=new();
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
          var controller=job.overlapTest.controller;
          controller.OnPhysicsOverlapTestJobDone(job);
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
          if(!ownedJobs.Contains(job))
           continue;
          var controller=job.overlapTest.controller;
          if(!controller.OnPhysicsOverlapTestJobDequeue(job)){
           ReturnJob(job);
           continue;
          }
          narrowphaseJobsRunning.Add(job);
         }
        }
        internal void Enqueue(OverlapNonAllocNarrowphaseNonConvexMeshJob job){
         if(!narrowphaseJobsQueuedSet.Add(job))
          return;
         narrowphaseJobsQueued.Enqueue(job);
        }
     internal readonly HashSet<OverlapNonAllocNarrowphaseNonConvexMeshJob>jobsToReturn=new();
        internal void ReturnJob(OverlapNonAllocNarrowphaseNonConvexMeshJob job){
         if(narrowphaseJobsRunning.Contains(job)){
          jobsToReturn.Add(job);
          return;
         }
         ReturnJobNow(job);
        }
        void ReturnJobNow(OverlapNonAllocNarrowphaseNonConvexMeshJob job){
         if(!ownedJobs.Remove(job))
          return;
         jobsToReturn.Remove(job);
         if(job.overlapTest.jobs.TryGetValue(job.candidateInstanceId,out var current)&&
            ReferenceEquals(current,job))
          job.overlapTest.jobs.Remove(job.candidateInstanceId);
         OverlapNonAllocNarrowphaseNonConvexMeshJob.pool.Return(job);
        }
        internal int OverlapNonAllocBroadphase(
         Collider collider,
         Collider[]ignoredColliders,
         int ignoredLayersMask,
         ref Collider[]overlaps,
         Dictionary<int,Collider>overlapColliders,
         Dictionary<int,TransformSnapshot>candidates,
         Dictionary<int,bool>overlapResults,
         HashSet<int>currentCandidates,
         List<int> staleCandidates,
         VolumeCategory category,
         out bool bufferSaturated,
         bool growBuffer=true
        ){
         bufferSaturated=false;
         if(collider==null||!collider.enabled||!collider.gameObject.activeInHierarchy){
          OnFail();
          return 0;
         }
         if(candidates==null||overlapResults==null||currentCandidates==null||staleCandidates==null){
          OnFail();
          return 0;
         }
         int layerMask=GetLayerMask(category);
         layerMask&=~ignoredLayersMask;
         if(layerMask==0){
          OnFail();
          return 0;
         }
         var queryTriggerInteraction=GetQueryTriggerInteraction(category);
         if(overlaps==null){
          OnFail();
          return 0;
         }
         if(overlaps.Length<=0){
          if(!growBuffer){
           bufferSaturated=true;
           OnFail();
           return 0;
          }
          Array.Resize(ref overlaps,8);
         }
         Bounds bounds=collider.bounds;
         if(bounds.size==Vector3.zero){
          OnFail();
          return 0;
         }
         int count;
         do{
          count=Physics.OverlapBoxNonAlloc(
           bounds.center,
           bounds.extents,
           overlaps,
           Quaternion.identity,
           layerMask,
           queryTriggerInteraction
          );
          if(count<overlaps.Length)break;
          if(!growBuffer){
           bufferSaturated=true;
           break;
          }
          if(overlaps.Length>int.MaxValue/2){
           bufferSaturated=true;
           break;
          }
          Array.Resize(ref overlaps,overlaps.Length*2);
         }while(true);
         int overlapsCount=0;
         currentCandidates.Clear();
         for(int i=0;i<count;++i){
          Collider other=overlaps[i];
          if(other==null||other==collider||!other.enabled||!other.gameObject.activeInHierarchy)
           continue;
          bool ignored=false;
          if(ignoredColliders!=null){
           for(int j=0;j<ignoredColliders.Length;++j){
            if(other==ignoredColliders[j]){
             ignored=true;
             break;
            }
           }
          }
          if(ignored)
           continue;
          overlaps[overlapsCount++]=other;
          int instanceId=other.GetInstanceID();
          currentCandidates.Add(instanceId);
          if(candidates.TryGetValue(instanceId,out var snapshot)){
           if(snapshot.HasChanged(other.transform)){
            candidates[instanceId]=new TransformSnapshot(other.transform);
            overlapResults.Remove(instanceId);
           }
          }else{
           candidates.Add(instanceId,new TransformSnapshot(other.transform));
          }
          overlapColliders[instanceId]=other;
         }
         if(!bufferSaturated){
          staleCandidates.Clear();
          foreach(var kvp in candidates){
           if(!currentCandidates.Contains(kvp.Key))
            staleCandidates.Add(kvp.Key);
          }
          for(int i=0;i<staleCandidates.Count;++i){
           int instanceId=staleCandidates[i];
           candidates.Remove(instanceId);
           overlapResults.Remove(instanceId);
           overlapColliders.Remove(instanceId);
          }
         }
         return overlapsCount;
            void OnFail(){
             ClearOverlapResults(
              overlapColliders,
              candidates,
              overlapResults,
              currentCandidates,
              staleCandidates
             );
            }
        }
        internal void ClearOverlapResults(
         Dictionary<int,Collider>overlapColliders,
         Dictionary<int,TransformSnapshot>candidates,
         Dictionary<int,bool>overlapResults,
         HashSet<int>currentCandidates,
         List<int>staleCandidates
        ){
         overlapColliders?.Clear();
         candidates?.Clear();
         overlapResults?.Clear();
         currentCandidates?.Clear();
         staleCandidates?.Clear();
        }
        internal int OverlapNonAllocNarrowphase(
         OverlapTest overlapTest,
         Dictionary<int,OverlapNonAllocNarrowphaseNonConvexMeshJob>jobs,
         Collider collider,
         Collider[]overlaps,
         int overlapsCount,
         Dictionary<int,TransformSnapshot>candidates,
         Dictionary<int,bool>overlapResults,
         out bool anySync,
         out bool anyAsync
        ){
         anySync=false;
         anyAsync=false;
         int penetrationsCount=0;
         for(int i=0;i<overlapsCount;++i){
          Collider other=overlaps[i];
          if(other==null)
           continue;
          int instanceId=other.GetInstanceID();
          if(overlapResults.TryGetValue(instanceId,out bool isPenetrating)){
           if(isPenetrating){
            ++penetrationsCount;
            anySync=true;
           }
           continue;
          }
          isPenetrating=Narrowphase(overlapTest,collider,other,instanceId,candidates[instanceId],out var job);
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
             OverlapTest overlapTest,
             Collider colliderA,
             Collider colliderB,
             int candidateInstanceId,
             TransformSnapshot candidateSnapshot,
             out OverlapNonAllocNarrowphaseNonConvexMeshJob job
            ){
             job=null;
             bool isNonConvexA=colliderA is MeshCollider meshA&&!meshA.convex;
             bool isNonConvexB=colliderB is MeshCollider meshB&&!meshB.convex;
             if(isNonConvexA&&isNonConvexB){
              job=OverlapNonAllocNarrowphaseNonConvexMeshJob.pool.Rent();
              job.overlapTest=overlapTest;
              ownedJobs.Add(job);
              return NarrowphaseNonConvexMesh(
               job,
               (MeshCollider)colliderA,
               (MeshCollider)colliderB,
               candidateInstanceId,
               candidateSnapshot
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
         OverlapNonAllocNarrowphaseNonConvexMeshJob job,
         MeshCollider meshA,
         MeshCollider meshB,
         int candidateInstanceId,
         TransformSnapshot candidateSnapshot
        ){
         if(meshA==null||
            meshB==null||
            !meshA.enabled||
            !meshB.enabled||
            !meshA.gameObject.activeInHierarchy||
            !meshB.gameObject.activeInHierarchy)
          return false;
         Mesh sharedMeshA=meshA.sharedMesh;
         Mesh sharedMeshB=meshB.sharedMesh;
         if(sharedMeshA==null||
            sharedMeshB==null)
          return false;
         var  colliderSharedData=GetSharedMeshData(sharedMeshA);
         var candidateSharedData=GetSharedMeshData(sharedMeshB);
         //Logs.Debug(()=>"sharedMeshDataByMesh.Count:"+sharedMeshDataByMesh.Count);
         if( colliderSharedData==null||
            candidateSharedData==null)
          return false;
         job.dirty=true;
         job. colliderSharedMeshData= colliderSharedData;
         job.candidateSharedMeshData=candidateSharedData;
         var  colliderData= colliderSharedData.meshData;
         var candidateData=candidateSharedData.meshData;
         var  colliderTransform=meshA.transform;
         var candidateTransform=meshB.transform;
         var nativeData=job.nativeData;
         job.candidateInstanceId=candidateInstanceId;
         job.candidateSnapshot=candidateSnapshot;
         nativeData.result=new NativeReference<bool>(Allocator.Persistent);
         nativeData.result.Value=false;
         job.jobRuntime=new JobRuntime{
          collider=new JobRuntime.JobRuntimeMeshData{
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
          candidate=new JobRuntime.JobRuntimeMeshData{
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
           colliderTriangles= colliderSharedData.triangles,
          candidateTriangles=candidateSharedData.triangles,
           colliderNodes= colliderSharedData.nodes,
          candidateNodes=candidateSharedData.nodes,
           colliderTriangleIndices= colliderSharedData.triangleIndices,
          candidateTriangleIndices=candidateSharedData.triangleIndices,
          result=job.nativeData.result,
         };
         job.pending=true;
         return true;
        }
     internal readonly Dictionary<Mesh,SharedMeshData>sharedMeshDataByMesh=new();
        internal class SharedMeshData{
         internal Mesh mesh;
         internal MeshData meshData=new();
         internal Mesh.MeshDataArray meshDataArray;
         internal bool hasMeshDataArray;
         internal NativeArray<byte   >vertices;
         internal NativeArray<ushort >indices16;
         internal NativeArray<int    >indices32;
         internal bool ownsIndices16;
         internal bool ownsIndices32;
         internal NativeArray<SubMesh>subMeshes;
         internal NativeArray<OverlapNonAllocNarrowphaseNonConvexMeshJob.JobRuntime.BoundingVolumeHierarchyTriangle>triangles;
         internal NativeArray<OverlapNonAllocNarrowphaseNonConvexMeshJob.JobRuntime.BoundingVolumeHierarchyNode>nodes;
         internal NativeArray<int>triangleIndices;
         internal void Dispose(){
          vertices=default;
          if(ownsIndices16&&indices16.IsCreated)indices16.Dispose();
          if(ownsIndices32&&indices32.IsCreated)indices32.Dispose();
          ownsIndices16=false;
          ownsIndices32=false;
          indices16=default;
          indices32=default;
          if(subMeshes.IsCreated)
           subMeshes.Dispose();
          if(hasMeshDataArray){
           meshDataArray.Dispose();
           hasMeshDataArray=false;
          }
          mesh=null;
          if(triangles.IsCreated)triangles.Dispose();
          if(nodes.IsCreated)nodes.Dispose();
          if(triangleIndices.IsCreated)triangleIndices.Dispose();
          triangles=default;
          nodes=default;
          triangleIndices=default;
          meshData.OnDispose();
         }
        }
        internal SharedMeshData GetSharedMeshData(Mesh mesh){
         if(mesh==null)return null;
         if(sharedMeshDataByMesh.TryGetValue(mesh,out var data))
          return data;
         data=BuildSharedMeshData(mesh);
         if(data==null)return null;
         sharedMeshDataByMesh.Add(mesh,data);
         return data;
        }
     internal Mesh[]meshes=new Mesh[1];
        SharedMeshData BuildSharedMeshData(Mesh mesh){
         var data=new SharedMeshData{
          mesh=mesh
         };
         try{
          meshes[0]=mesh;
          data.meshDataArray=Mesh.AcquireReadOnlyMeshData(meshes);
          data.hasMeshDataArray=true;
          var meshData=data.meshDataArray[0];
          if(!TryGetMeshData(meshData,data.meshData))
           throw new InvalidOperationException("'invalid mesh data.'");
          if(!TryGetMeshBuffers(
           meshData,
           data.meshData,
           out data.vertices,
           out data.indices16,
           out data.indices32
          ))
           throw new InvalidOperationException("'invalid mesh buffers.'");
          if(data.meshData.indexFormat==IndexFormat.UInt16)
           data.ownsIndices32=true;
          else
           data.ownsIndices16=true;
          data.subMeshes=new NativeArray<SubMesh>(
           data.meshData.subMeshes,
           Allocator.Persistent
          );
          if(!TryBuildSharedMeshBoundingVolumeHierarchy(data))
           throw new InvalidOperationException("'failed to build shared mesh bvh.'");
          return data;
         }catch(Exception exception){
          Logs.Error("'failed to build shared mesh data:"+mesh.name+"';"+exception);
          data.Dispose();
          return null;
         }
        }
        bool TryGetMeshData(
         Mesh.MeshData meshData,
         MeshData data
        ){
         if(meshData.vertexCount<=0||
            meshData.subMeshCount<=0||
            !meshData.HasVertexAttribute(VertexAttribute.Position))
          return false;
         data.vertexCount=meshData.vertexCount;
         int stream=meshData.GetVertexAttributeStream(VertexAttribute.Position);
         if(stream<0)
          return false;
         data.positionFormat=meshData.GetVertexAttributeFormat(VertexAttribute.Position);
         data.positionDimension=meshData.GetVertexAttributeDimension(VertexAttribute.Position);
         data.positionStream=stream;
         data.positionOffset=meshData.GetVertexAttributeOffset(VertexAttribute.Position);
         data.vertexStride=meshData.GetVertexBufferStride(stream);
         if(data.positionFormat!=VertexAttributeFormat.Float32&&
            data.positionFormat!=VertexAttributeFormat.Float16)
          return false;
         int positionSize=data.positionFormat==VertexAttributeFormat.Float32?4:2;
         if(data.positionDimension<3||
            data.vertexStride<=0)
          return false;
         if(data.positionOffset<0||
            data.positionOffset+data.positionDimension*positionSize>data.vertexStride)
          return false;
         var vertexData=meshData.GetVertexData<byte>(stream);
         if(vertexData.Length<(long)data.vertexCount*data.vertexStride)
          return false;
         data.indexFormat=meshData.indexFormat;
         int indexBufferLength;
         switch(data.indexFormat){
          case IndexFormat.UInt16:
           indexBufferLength=meshData.GetIndexData<ushort>().Length;
           break;
          case IndexFormat.UInt32:
           indexBufferLength=meshData.GetIndexData<uint>().Length;
           break;
          default:
           return false;
         }
         Array.Resize(ref data.subMeshes,meshData.subMeshCount);
         long totalIndexCount=0;
         for(int i=0;i<meshData.subMeshCount;++i){
          var subMesh=meshData.GetSubMesh(i);
          if(subMesh.topology!=MeshTopology.Triangles||
             subMesh.indexCount%3!=0||
             subMesh.indexStart<0||
             subMesh.indexCount<0||
             (long)subMesh.indexStart+subMesh.indexCount>indexBufferLength)
           return false;
          data.subMeshes[i]=new SubMesh{
           indexStart=subMesh.indexStart,
           indexCount=subMesh.indexCount,
           baseVertex=subMesh.baseVertex
          };
          totalIndexCount+=subMesh.indexCount;
          if(totalIndexCount>int.MaxValue)
           return false;
         }
         data.indexCount=(int)totalIndexCount;
         return data.indexCount>=3&&data.indexCount%3==0;
        }
        bool TryGetMeshBuffers(
         Mesh.MeshData meshData,
         MeshData data,
         out NativeArray<byte>vertices,
         out NativeArray<ushort>indices16,
         out NativeArray<int>indices32
        ){
         vertices=default;
         indices16=default;
         indices32=default;
         vertices=meshData.GetVertexData<byte>(data.positionStream);
         switch(data.indexFormat){
          case IndexFormat.UInt16:
           indices16=meshData.GetIndexData<ushort>();
           indices32=new NativeArray<int>(1,Allocator.Persistent);
           break;
          case IndexFormat.UInt32:
           indices32=meshData.GetIndexData<int>();
           indices16=new NativeArray<ushort>(1,Allocator.Persistent);
           break;
          default:return false;
         }
         return true;
        }
        bool TryBuildSharedMeshBoundingVolumeHierarchy(SharedMeshData data){
         using var triangles=new NativeList<OverlapNonAllocNarrowphaseNonConvexMeshJob.JobRuntime.BoundingVolumeHierarchyTriangle>(Allocator.TempJob);
         using var nodes=new NativeList<OverlapNonAllocNarrowphaseNonConvexMeshJob.JobRuntime.BoundingVolumeHierarchyNode>(Allocator.TempJob);
         using var triangleIndices=new NativeList<int>(Allocator.TempJob);
         var mesh=data.meshData;
         var runtimeMesh=new OverlapNonAllocNarrowphaseNonConvexMeshJob.JobRuntime.JobRuntimeMeshData{
          vertexCount=mesh.vertexCount,
          indexCount=mesh.indexCount,
          vertexStride=mesh.vertexStride,
          positionOffset=mesh.positionOffset,
          positionDimension=mesh.positionDimension,
          positionFormat=mesh.positionFormat,
          indexFormat=mesh.indexFormat
         };
         if(!OverlapNonAllocNarrowphaseNonConvexMeshJob.JobRuntime.TryExtractTriangles(
          runtimeMesh,
          data.vertices,
          data.indices16,
          data.indices32,
          data.subMeshes,
          float4x4.identity,
          triangles
         ))
          return false;
         if(!OverlapNonAllocNarrowphaseNonConvexMeshJob.JobRuntime.TryBuildBoundingVolumeHierarchy(
          triangles,
          nodes,
          triangleIndices
         ))
          return false;
         data.triangles=new NativeArray<OverlapNonAllocNarrowphaseNonConvexMeshJob.JobRuntime.BoundingVolumeHierarchyTriangle>(
          triangles.AsArray(),
          Allocator.Persistent
         );
         data.nodes=new NativeArray<OverlapNonAllocNarrowphaseNonConvexMeshJob.JobRuntime.BoundingVolumeHierarchyNode>(
          nodes.AsArray(),
          Allocator.Persistent
         );
         data.triangleIndices=new NativeArray<int>(
          triangleIndices.AsArray(),
          Allocator.Persistent
         );
         return true;
        }
    }
}