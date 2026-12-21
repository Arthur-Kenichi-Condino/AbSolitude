using AKCondinoO.Bootstrap;
using AKCondinoO.Utilities;
using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using static AKCondinoO.SimObjects.SimObjectCollisionController;
using static AKCondinoO.SimObjects.SimObjectCollisionVolumeDefinition;
using static AKCondinoO.SimObjects.SimObjectPhysics.OverlapNonAllocNarrowphaseNonConvexMeshJob;
using static AKCondinoO.SimObjects.SimObjectPhysics.OverlapNonAllocNarrowphaseNonConvexMeshJob.NativeData;
namespace AKCondinoO.SimObjects{
    internal class SimObjectPhysics{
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
        internal int OverlapNonAllocBroadphase(
         Collider collider,
         Collider[]ignoredColliders,
         int ignoredLayersMask,
         ref Collider[]overlaps,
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
          }
         }
         return overlapsCount;
            void OnFail(){
             ClearOverlapResults(
              candidates,
              overlapResults,
              currentCandidates,
              staleCandidates
             );
            }
        }
        internal void ClearOverlapResults(
         Dictionary<int,TransformSnapshot>candidates,
         Dictionary<int,bool>overlapResults,
         HashSet<int>currentCandidates,
         List<int>staleCandidates
        ){
         candidates?.Clear();
         overlapResults?.Clear();
         currentCandidates?.Clear();
         staleCandidates?.Clear();
        }
        internal int OverlapNonAllocNarrowphase(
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
          isPenetrating=Narrowphase(collider,other,instanceId,candidates[instanceId],out var job);
          if(job!=null){
           jobs[instanceId]=job;
          }
          bool pending=job!=null&&job.pending;
          if(pending){
           anyAsync=true;
          }
          overlapResults[instanceId]=isPenetrating;
          if(isPenetrating){
           ++penetrationsCount;
           if(!pending){
            anySync=true;
           }
          }
         }
         return penetrationsCount;
            bool Narrowphase(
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
     internal Mesh[]meshes=new Mesh[2];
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
         meshes[0]=sharedMeshA;
         meshes[1]=sharedMeshB;
         var colliderTransform=meshA.transform;
         var candidateTransform=meshB.transform;
         job.dirty=true;
         var nativeData=job.nativeData;
         nativeData.meshDataArray=Mesh.AcquireReadOnlyMeshData(meshes);
         nativeData.hasMeshDataArray=true;
         if(!TryGetMeshData(nativeData.meshDataArray[0],out job.collider)||
            !TryGetMeshData(nativeData.meshDataArray[1],out job.candidate))
          return false;
         if(
          !TryGetMeshBuffers(
           nativeData.meshDataArray[0],
           job.collider,
           out nativeData.colliderVertices,
           out nativeData.colliderIndices16,
           ref nativeData.ownsColliderIndices16,
           out nativeData.colliderIndices32,
           ref nativeData.ownsColliderIndices32
          )||
          !TryGetMeshBuffers(
           nativeData.meshDataArray[1],
           job.candidate,
           out nativeData.candidateVertices,
           out nativeData.candidateIndices16,
           ref nativeData.ownsCandidateIndices16,
           out nativeData.candidateIndices32,
           ref nativeData.ownsCandidateIndices32
          )
         )
          return false;
         job.candidateInstanceId=candidateInstanceId;
         job.candidateSnapshot=candidateSnapshot;
         nativeData.colliderSubMeshes=new NativeArray<SubMesh>(
          job.collider.subMeshes,
          Allocator.Persistent
         );
         nativeData.candidateSubMeshes=new NativeArray<SubMesh>(
          job.candidate.subMeshes,
          Allocator.Persistent
         );
         nativeData.result=new NativeReference<bool>(Allocator.Persistent);
         nativeData.result.Value=false;
         job.jobRuntime=new JobRuntime{
          collider=new JobRuntime.JobRuntimeMeshData{
           vertexCount=job.collider.vertexCount,
           indexCount=job.collider.indexCount,
           vertexStride=job.collider.vertexStride,
           positionOffset=job.collider.positionOffset,
           positionDimension=job.collider.positionDimension,
           positionFormat=job.collider.positionFormat,
           indexFormat=job.collider.indexFormat,
           localToWorld=MathUtil.ToFloat4x4(colliderTransform.localToWorldMatrix),
           worldToLocal=MathUtil.ToFloat4x4(colliderTransform.worldToLocalMatrix),
          },
          candidate=new JobRuntime.JobRuntimeMeshData{
           vertexCount=job.candidate.vertexCount,
           indexCount=job.candidate.indexCount,
           vertexStride=job.candidate.vertexStride,
           positionOffset=job.candidate.positionOffset,
           positionDimension=job.candidate.positionDimension,
           positionFormat=job.candidate.positionFormat,
           indexFormat=job.candidate.indexFormat,
           localToWorld=MathUtil.ToFloat4x4(candidateTransform.localToWorldMatrix),
           worldToLocal=MathUtil.ToFloat4x4(candidateTransform.worldToLocalMatrix),
          },
          colliderVertices=nativeData.colliderVertices,
          candidateVertices=nativeData.candidateVertices,
          colliderIndices16=nativeData.colliderIndices16,
          candidateIndices16=nativeData.candidateIndices16,
          colliderIndices32=nativeData.colliderIndices32,
          candidateIndices32=nativeData.candidateIndices32,
          colliderSubMeshes=nativeData.colliderSubMeshes,
          candidateSubMeshes=nativeData.candidateSubMeshes,
          result=nativeData.result,
         };
         job.pending=true;
         return true;
        }
        bool TryGetMeshData(
         Mesh.MeshData meshData,
         out MeshData data
        ){
         data=default;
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
         data.subMeshes=new SubMesh[meshData.subMeshCount];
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
         ref bool ownsIndices16,
         out NativeArray<int>indices32,
         ref bool ownsIndices32
        ){
         vertices=default;
         indices16=default;
         indices32=default;
         vertices=meshData.GetVertexData<byte>(data.positionStream);
         switch(data.indexFormat){
          case IndexFormat.UInt16:
           indices16=meshData.GetIndexData<ushort>();
           indices32=new NativeArray<int>(0,Allocator.Persistent);
           ownsIndices32=true;
           break;
          case IndexFormat.UInt32:
           indices32=meshData.GetIndexData<int>();
           indices16=new NativeArray<ushort>(0,Allocator.Persistent);
           ownsIndices16=true;
           break;
          default:
           return false;
         }
         return true;
        }
        internal class OverlapNonAllocNarrowphaseNonConvexMeshJob{
         internal static readonly Utilities.ObjectPool<OverlapNonAllocNarrowphaseNonConvexMeshJob>pool=
          Pool.GetPool<OverlapNonAllocNarrowphaseNonConvexMeshJob>(
           "",
           ()=>new(),
           (OverlapNonAllocNarrowphaseNonConvexMeshJob item)=>{item.Dispose();},
           false
          );
            internal void Dispose(){
             handle.Complete();
             handle=default;
             jobRuntime=default;
             collider=default;
             candidate=default;
             nativeData.OnDispose();
             colliderSnapshot=default;
             candidateInstanceId=default;
             candidateSnapshot=default;
             pending=false;
             scheduled=false;
             dirty=false;
             overlapTest=null;
            }
         internal OverlapTest overlapTest;
         internal bool dirty;
         internal bool pending;
         internal bool scheduled;
         internal TransformSnapshot colliderSnapshot;
         internal int candidateInstanceId;
         internal TransformSnapshot candidateSnapshot;
         internal MeshData collider;
         internal MeshData candidate;
            internal struct MeshData{
             internal int vertexCount;
             internal int indexCount;
             internal int vertexStride;
             internal int positionOffset;
             internal int positionStream;
             internal int positionDimension;
             internal VertexAttributeFormat positionFormat;
             internal IndexFormat indexFormat;
             internal SubMesh[]subMeshes;
            }
            internal struct SubMesh{
             internal int indexStart;
             internal int indexCount;
             internal int baseVertex;
            }
         internal readonly NativeData nativeData=new();
            internal sealed class NativeData{
             internal Mesh.MeshDataArray meshDataArray;
             internal bool hasMeshDataArray;
             internal NativeArray<byte>colliderVertices;
             internal NativeArray<byte>candidateVertices;
             internal NativeArray<ushort>colliderIndices16;
             internal NativeArray<ushort>candidateIndices16;
             internal NativeArray<int>colliderIndices32;
             internal NativeArray<int>candidateIndices32;
             internal NativeArray<SubMesh>colliderSubMeshes;
             internal NativeArray<SubMesh>candidateSubMeshes;
             internal NativeReference<bool>result;
             internal bool ownsColliderIndices16;
             internal bool ownsCandidateIndices16;
             internal bool ownsColliderIndices32;
             internal bool ownsCandidateIndices32;
                internal void OnDispose(){
                 colliderVertices=default;
                 candidateVertices=default;
                 if(ownsColliderIndices16&&colliderIndices16.IsCreated)colliderIndices16.Dispose();
                 if(ownsCandidateIndices16&&candidateIndices16.IsCreated)candidateIndices16.Dispose();
                 if(ownsColliderIndices32&&colliderIndices32.IsCreated)colliderIndices32.Dispose();
                 if(ownsCandidateIndices32&&candidateIndices32.IsCreated)candidateIndices32.Dispose();
                 colliderIndices16=default;
                 candidateIndices16=default;
                 colliderIndices32=default;
                 candidateIndices32=default;
                 ownsColliderIndices16=false;
                 ownsCandidateIndices16=false;
                 ownsColliderIndices32=false;
                 ownsCandidateIndices32=false;
                 if(colliderSubMeshes.IsCreated)colliderSubMeshes.Dispose();
                 if(candidateSubMeshes.IsCreated)candidateSubMeshes.Dispose();
                 colliderSubMeshes=default;
                 candidateSubMeshes=default;
                 if(result.IsCreated)result.Dispose();
                 result=default;
                 if(hasMeshDataArray){
                  meshDataArray.Dispose();
                  hasMeshDataArray=false;
                 }
                 meshDataArray=default;
                }
            }
         internal JobHandle handle;
         internal JobRuntime jobRuntime;
            internal struct JobRuntime:IJob{
             internal JobRuntimeMeshData collider;
             internal JobRuntimeMeshData candidate;
                internal struct JobRuntimeMeshData{
                 internal int vertexCount;
                 internal int indexCount;
                 internal int vertexStride;
                 internal int positionOffset;
                 internal int positionDimension;
                 internal VertexAttributeFormat positionFormat;
                 internal IndexFormat indexFormat;
                 internal float4x4 localToWorld;
                 internal float4x4 worldToLocal;
                }
             [ReadOnly]internal NativeArray<byte>colliderVertices;
             [ReadOnly]internal NativeArray<byte>candidateVertices;
             [ReadOnly]internal NativeArray<ushort>colliderIndices16;
             [ReadOnly]internal NativeArray<ushort>candidateIndices16;
             [ReadOnly]internal NativeArray<int>colliderIndices32;
             [ReadOnly]internal NativeArray<int>candidateIndices32;
             [ReadOnly]internal NativeArray<SubMesh>colliderSubMeshes;
             [ReadOnly]internal NativeArray<SubMesh>candidateSubMeshes;
             internal NativeReference<bool>result;
                public void Execute(){
                 result.Value=true;
                 NativeList<BoundingVolumeHierarchyNode>colliderBoundingVolumeHierarchyNodes=default;
                 NativeList<BoundingVolumeHierarchyNode>candidateBoundingVolumeHierarchyNodes=default;
                 NativeList<BoundingVolumeHierarchyTriangle>colliderTriangles=default;
                 NativeList<BoundingVolumeHierarchyTriangle>candidateTriangles=default;
                 NativeList<int>colliderTriangleIndices=default;
                 NativeList<int>candidateTriangleIndices=default;
                 //  Collision test.
                 try{
                  //  Construir BVHs.
                  colliderBoundingVolumeHierarchyNodes=new NativeList<BoundingVolumeHierarchyNode>(Allocator.TempJob);
                  candidateBoundingVolumeHierarchyNodes=new NativeList<BoundingVolumeHierarchyNode>(Allocator.TempJob);
                  colliderTriangles=new NativeList<BoundingVolumeHierarchyTriangle>(Allocator.TempJob);
                  candidateTriangles=new NativeList<BoundingVolumeHierarchyTriangle>(Allocator.TempJob);
                  colliderTriangleIndices=new NativeList<int>(Allocator.TempJob);
                  candidateTriangleIndices=new NativeList<int>(Allocator.TempJob);
                  float4x4 candidateToCollider=math.mul(
                   collider.worldToLocal,
                   candidate.localToWorld
                  );
                  if(!TryExtractTriangles(
                   collider,
                   colliderVertices,
                   colliderIndices16,
                   colliderIndices32,
                   colliderSubMeshes,
                   float4x4.identity,
                   colliderTriangles
                   )||
                   !TryExtractTriangles(
                   candidate,
                   candidateVertices,
                   candidateIndices16,
                   candidateIndices32,
                   candidateSubMeshes,
                   candidateToCollider,
                   candidateTriangles
                   )){
                   return;
                  }
                  if(!TryBuildBoundingVolumeHierarchy(
                   colliderTriangles,
                   colliderBoundingVolumeHierarchyNodes,
                   colliderTriangleIndices
                   )||
                   !TryBuildBoundingVolumeHierarchy(
                   candidateTriangles,
                   candidateBoundingVolumeHierarchyNodes,
                   candidateTriangleIndices
                   )){
                   return;
                  }
                  //  Detectar interseções.
                  result.Value=TryFindTriangleIntersections(
                   colliderBoundingVolumeHierarchyNodes,
                   candidateBoundingVolumeHierarchyNodes,
                   colliderTriangles,
                   candidateTriangles,
                   colliderTriangleIndices,
                   candidateTriangleIndices
                  );
                  //  Publicar resultado.
                 }catch{
                  throw;
                 }finally{
                  if(colliderBoundingVolumeHierarchyNodes.IsCreated)colliderBoundingVolumeHierarchyNodes.Dispose();
                  if(candidateBoundingVolumeHierarchyNodes.IsCreated)candidateBoundingVolumeHierarchyNodes.Dispose();
                  if(colliderTriangles.IsCreated)colliderTriangles.Dispose();
                  if(candidateTriangles.IsCreated)candidateTriangles.Dispose();
                  if(colliderTriangleIndices.IsCreated)colliderTriangleIndices.Dispose();
                  if(candidateTriangleIndices.IsCreated)candidateTriangleIndices.Dispose();
                 }
                }
                static bool TryExtractTriangles(
                 JobRuntimeMeshData mesh,
                 NativeArray<byte>vertices,
                 NativeArray<ushort>indices16,
                 NativeArray<int>indices32,
                 NativeArray<SubMesh>subMeshes,
                 float4x4 localToCollider,
                 NativeList<BoundingVolumeHierarchyTriangle>triangles
                ){
                 for(int s=0;s<subMeshes.Length;++s){
                  var subMesh=subMeshes[s];
                  for(int i=0;i<subMesh.indexCount;i+=3){
                   int indexStart=subMesh.indexStart+i;
                   if(!TryGetIndex(indexStart,indices16,indices32,mesh.indexFormat,out int indexA)||
                      !TryGetIndex(indexStart+1,indices16,indices32,mesh.indexFormat,out int indexB)||
                      !TryGetIndex(indexStart+2,indices16,indices32,mesh.indexFormat,out int indexC))
                    return false;
                   long vertexA=(long)indexA+subMesh.baseVertex;
                   long vertexB=(long)indexB+subMesh.baseVertex;
                   long vertexC=(long)indexC+subMesh.baseVertex;
                   if(vertexA<0||vertexA>=mesh.vertexCount||
                      vertexB<0||vertexB>=mesh.vertexCount||
                      vertexC<0||vertexC>=mesh.vertexCount)
                    return false;
                   if(!TryGetVertexPosition(vertices,mesh,(int)vertexA,out float3 a)||
                      !TryGetVertexPosition(vertices,mesh,(int)vertexB,out float3 b)||
                      !TryGetVertexPosition(vertices,mesh,(int)vertexC,out float3 c))
                    return false;
                   a=math.transform(localToCollider,a);
                   b=math.transform(localToCollider,b);
                   c=math.transform(localToCollider,c);
                   if(!math.all(math.isfinite(a))||
                      !math.all(math.isfinite(b))||
                      !math.all(math.isfinite(c)))
                    return false;
                   triangles.Add(new BoundingVolumeHierarchyTriangle{
                    a=a,
                    b=b,
                    c=c,
                    min=math.min(a,math.min(b,c)),
                    max=math.max(a,math.max(b,c)),
                    centroid=(a+b+c)/3f
                   });
                  }
                 }
                 return triangles.Length>0;
                }
                internal struct BoundingVolumeHierarchyTriangle{
                 internal float3 a;
                 internal float3 b;
                 internal float3 c;
                 internal float3 min;
                 internal float3 max;
                 internal float3 centroid;
                }
                static bool TryGetIndex(
                 int indexStart,
                 NativeArray<ushort>indices16,
                 NativeArray<int>indices32,
                 IndexFormat indexFormat,
                 out int index
                ){
                 index=0;
                 switch(indexFormat){
                  case IndexFormat.UInt16:
                   if(indexStart<0||indexStart>=indices16.Length)return false;
                   index=indices16[indexStart];
                   return true;
                  case IndexFormat.UInt32:
                   if(indexStart<0||indexStart>=indices32.Length)return false;
                   index=indices32[indexStart];
                   return index>=0;
                  default:
                   return false;
                 }
                }
                static bool TryGetVertexPosition(
                 NativeArray<byte>vertices,
                 JobRuntimeMeshData mesh,
                 int vertexIndex,
                 out float3 position
                ){
                 position=default;
                 if(vertexIndex<0||vertexIndex>=mesh.vertexCount)
                  return false;
                 long byteOffset=(long)vertexIndex*mesh.vertexStride+mesh.positionOffset;
                 int componentSize=mesh.positionFormat==VertexAttributeFormat.Float32?4:2;
                 if(byteOffset<0||
                    byteOffset+componentSize*3>vertices.Length)
                  return false;
                 unsafe{
                  byte*source=(byte*)NativeArrayUnsafeUtility.GetUnsafeReadOnlyPtr(vertices)+byteOffset;
                  if(mesh.positionFormat==VertexAttributeFormat.Float32){
                   float x,y,z;
                   UnsafeUtility.MemCpy(&x,source,4);
                   UnsafeUtility.MemCpy(&y,source+4,4);
                   UnsafeUtility.MemCpy(&z,source+8,4);
                   position=new float3(x,y,z);
                  }else if(mesh.positionFormat==VertexAttributeFormat.Float16){
                   ushort x,y,z;
                   UnsafeUtility.MemCpy(&x,source,2);
                   UnsafeUtility.MemCpy(&y,source+2,2);
                   UnsafeUtility.MemCpy(&z,source+4,2);
                   position=new float3(
                    math.f16tof32(x),
                    math.f16tof32(y),
                    math.f16tof32(z)
                   );
                  }else return false;
                 }
                 return math.all(math.isfinite(position));
                }
                static bool TryBuildBoundingVolumeHierarchy(
                 NativeList<BoundingVolumeHierarchyTriangle>triangles,
                 NativeList<BoundingVolumeHierarchyNode>nodes,
                 NativeList<int>triangleIndices
                ){
                 if(triangles.Length<=0)
                  return false;
                 for(int i=0;i<triangles.Length;++i)
                  triangleIndices.Add(i);
                 float3 min=new(float.PositiveInfinity);
                 float3 max=new(float.NegativeInfinity);
                 for(int i=0;i<triangles.Length;++i){
                  var triangle=triangles[i];
                  min=math.min(min,triangle.min);
                  max=math.max(max,triangle.max);
                 }
                 nodes.Add(new BoundingVolumeHierarchyNode{
                  min=min,
                  max=max,
                  left=-1,
                  right=-1,
                  firstTriangle=0,
                  triangleCount=triangles.Length
                 });
                 NativeList<BoundingVolumeHierarchyBuildData>building=
                  new(Allocator.TempJob);
                 try{
                  building.Add(new BoundingVolumeHierarchyBuildData{
                   nodeIndex=0,
                   firstTriangle=0,
                   triangleCount=triangles.Length
                  });
                  while(building.Length>0){
                   int dataIndex=building.Length-1;
                   var data=building[dataIndex];
                   building.RemoveAt(dataIndex);
                   min=new(float.PositiveInfinity);
                   max=new(float.NegativeInfinity);
                   float3 centroidMin=new(float.PositiveInfinity);
                   float3 centroidMax=new(float.NegativeInfinity);
                   int end=data.firstTriangle+data.triangleCount;
                   for(int i=data.firstTriangle;i<end;++i){
                    var triangle=triangles[triangleIndices[i]];
                    min=math.min(min,triangle.min);
                    max=math.max(max,triangle.max);
                    centroidMin=math.min(centroidMin,triangle.centroid);
                    centroidMax=math.max(centroidMax,triangle.centroid);
                   }
                   var node=nodes[data.nodeIndex];
                   node.min=min;
                   node.max=max;
                   //  Folha.
                   if(data.triangleCount<=4){
                    node.firstTriangle=data.firstTriangle;
                    node.triangleCount=data.triangleCount;
                    nodes[data.nodeIndex]=node;
                    continue;
                   }
                   float3 centroidSize=centroidMax-centroidMin;
                   int axis=centroidSize.y>centroidSize.x?1:0;
                   if(centroidSize.z>centroidSize[axis])
                    axis=2;
                   int middle=data.firstTriangle+data.triangleCount/2;
                   PartitionTriangleIndices(
                    triangleIndices,
                    triangles,
                    data.firstTriangle,
                    end-1,
                    middle,
                    axis
                   );
                   int leftCount=middle-data.firstTriangle;
                   int rightCount=end-middle;
                   int leftNode=nodes.Length;
                   int rightNode=leftNode+1;
                   nodes.Add(new BoundingVolumeHierarchyNode{
                    left=-1,
                    right=-1,
                    firstTriangle=0,
                    triangleCount=0
                   });
                   nodes.Add(new BoundingVolumeHierarchyNode{
                    left=-1,
                    right=-1,
                    firstTriangle=0,
                    triangleCount=0
                   });
                   node.left=leftNode;
                   node.right=rightNode;
                   node.firstTriangle=0;
                   node.triangleCount=0;
                   nodes[data.nodeIndex]=node;
                   building.Add(new BoundingVolumeHierarchyBuildData{
                    nodeIndex=rightNode,
                    firstTriangle=middle,
                    triangleCount=rightCount
                   });
                   building.Add(new BoundingVolumeHierarchyBuildData{
                    nodeIndex=leftNode,
                    firstTriangle=data.firstTriangle,
                    triangleCount=leftCount
                   });
                  }
                  return true;
                 }catch{
                  throw;
                 }finally{
                  if(building.IsCreated)
                   building.Dispose();
                 }
                }
                internal struct BoundingVolumeHierarchyNode{
                 internal float3 min;
                 internal float3 max;
                 internal int left;
                 internal int right;
                 internal int firstTriangle;
                 internal int triangleCount;
                }
                internal struct BoundingVolumeHierarchyBuildData{
                 internal int nodeIndex;
                 internal int firstTriangle;
                 internal int triangleCount;
                }
                static void PartitionTriangleIndices(
                 NativeList<int>indices,
                 NativeList<BoundingVolumeHierarchyTriangle>triangles,
                 int first,
                 int last,
                 int middle,
                 int axis
                ){
                 while(first<last){
                  int pivotPosition=first+(last-first)/2;
                  int tempPivot=indices[pivotPosition];
                  indices[pivotPosition]=indices[last];
                  indices[last]=tempPivot;
                  int pivot=indices[last];
                  float pivotValue=triangles[pivot].centroid[axis];
                  int store=first;
                  for(int i=first;i<last;++i){
                   int current=indices[i];
                   float value=triangles[current].centroid[axis];
                   if(value<pivotValue||
                      (value==pivotValue&&current<pivot)){
                    int temp=indices[store];
                    indices[store]=current;
                    indices[i]=temp;
                    ++store;
                   }
                  }
                  indices[last]=indices[store];
                  indices[store]=pivot;
                  if(store==middle)
                   return;
                  if(store<middle)
                   first=store+1;
                  else
                   last=store-1;
                 }
                }
                static bool TryFindTriangleIntersections(
                 NativeList<BoundingVolumeHierarchyNode>colliderNodes,
                 NativeList<BoundingVolumeHierarchyNode>candidateNodes,
                 NativeList<BoundingVolumeHierarchyTriangle>colliderTriangles,
                 NativeList<BoundingVolumeHierarchyTriangle>candidateTriangles,
                 NativeList<int>colliderTriangleIndices,
                 NativeList<int>candidateTriangleIndices
                ){
                 NativeList<BoundingVolumeHierarchyNodePair>stack=
                  new(Allocator.TempJob);
                 try{
                  stack.Add(new BoundingVolumeHierarchyNodePair{
                   colliderNode=0,
                   candidateNode=0
                  });
                  while(stack.Length>0){
                   int last=stack.Length-1;
                   var pair=stack[last];
                   stack.RemoveAt(last);
                   var colliderNode=colliderNodes[pair.colliderNode];
                   var candidateNode=candidateNodes[pair.candidateNode];
                   if(!AabbOverlaps(
                       colliderNode.min,
                       colliderNode.max,
                       candidateNode.min,
                       candidateNode.max
                      ))
                    continue;
                   bool colliderLeaf=colliderNode.triangleCount>0;
                   bool candidateLeaf=candidateNode.triangleCount>0;
                   if(colliderLeaf&&candidateLeaf){
                    //  Próximo passo: testar os triângulos das duas folhas.
                    for(int i=colliderNode.firstTriangle;
                        i<colliderNode.firstTriangle+colliderNode.triangleCount;
                        ++i){
                     var triangleA=colliderTriangles[colliderTriangleIndices[i]];
                     for(int j=candidateNode.firstTriangle;
                         j<candidateNode.firstTriangle+candidateNode.triangleCount;
                         ++j){
                      var triangleB=candidateTriangles[candidateTriangleIndices[j]];
                      if(TriangleTriangleOverlaps(triangleA,triangleB))
                       return true;
                     }
                    }
                    continue;
                   }
                   if(!colliderLeaf&&!candidateLeaf){
                    stack.Add(new BoundingVolumeHierarchyNodePair{
                     colliderNode=colliderNode.left,
                     candidateNode=candidateNode.left
                    });
                    stack.Add(new BoundingVolumeHierarchyNodePair{
                     colliderNode=colliderNode.left,
                     candidateNode=candidateNode.right
                    });
                    stack.Add(new BoundingVolumeHierarchyNodePair{
                     colliderNode=colliderNode.right,
                     candidateNode=candidateNode.left
                    });
                    stack.Add(new BoundingVolumeHierarchyNodePair{
                     colliderNode=colliderNode.right,
                     candidateNode=candidateNode.right
                    });
                   }else if(!colliderLeaf){
                    stack.Add(new BoundingVolumeHierarchyNodePair{
                     colliderNode=colliderNode.left,
                     candidateNode=pair.candidateNode
                    });
                    stack.Add(new BoundingVolumeHierarchyNodePair{
                     colliderNode=colliderNode.right,
                     candidateNode=pair.candidateNode
                    });
                   }else{
                    stack.Add(new BoundingVolumeHierarchyNodePair{
                     colliderNode=pair.colliderNode,
                     candidateNode=candidateNode.left
                    });
                    stack.Add(new BoundingVolumeHierarchyNodePair{
                     colliderNode=pair.colliderNode,
                     candidateNode=candidateNode.right
                    });
                   }
                  }
                  return false;
                 }catch{throw;}
                 finally{
                  if(stack.IsCreated)stack.Dispose();
                 }
                }
                static bool AabbOverlaps(
                 float3 minA,
                 float3 maxA,
                 float3 minB,
                 float3 maxB
                ){
                 return math.all(minA<=maxB)&&
                        math.all(maxA>=minB);
                }
                static bool TriangleTriangleOverlaps(
                 BoundingVolumeHierarchyTriangle a,
                 BoundingVolumeHierarchyTriangle b
                ){
                 float3 edgeA0=a.b-a.a;
                 float3 edgeA1=a.c-a.b;
                 float3 edgeA2=a.a-a.c;
                 float3 edgeB0=b.b-b.a;
                 float3 edgeB1=b.c-b.b;
                 float3 edgeB2=b.a-b.c;
                 float edgeScaleSq=math.max(
                  math.max(
                   math.lengthsq(edgeA0),
                   math.lengthsq(edgeA1)
                  ),
                  math.max(
                   math.lengthsq(edgeA2),
                   math.max(
                    math.lengthsq(edgeB0),
                    math.max(
                     math.lengthsq(edgeB1),
                     math.lengthsq(edgeB2)
                    )
                   )
                  )
                 );
                 //  Geometria degenerada: resultado conservador.
                 if(edgeScaleSq<=1e-20f)
                  return true;
                 float3 normalA=math.cross(edgeA0,a.c-a.a);
                 float3 normalB=math.cross(edgeB0,b.c-b.a);
                 float areaThreshold=edgeScaleSq*edgeScaleSq*1e-12f;
                 if(math.lengthsq(normalA)<=areaThreshold||
                    math.lengthsq(normalB)<=areaThreshold)
                  return true;
                 float epsilon=math.max(
                  math.sqrt(edgeScaleSq)*1e-6f,
                  1e-7f
                 );
                 //  Normais das faces.
                 if(AxisSeparates(a,b,normalA,epsilon)||
                    AxisSeparates(a,b,normalB,epsilon))
                  return false;
                 //  Produtos vetoriais entre as arestas.
                 if(AxisSeparates(a,b,math.cross(edgeA0,edgeB0),epsilon)||
                    AxisSeparates(a,b,math.cross(edgeA0,edgeB1),epsilon)||
                    AxisSeparates(a,b,math.cross(edgeA0,edgeB2),epsilon)||
                    AxisSeparates(a,b,math.cross(edgeA1,edgeB0),epsilon)||
                    AxisSeparates(a,b,math.cross(edgeA1,edgeB1),epsilon)||
                    AxisSeparates(a,b,math.cross(edgeA1,edgeB2),epsilon)||
                    AxisSeparates(a,b,math.cross(edgeA2,edgeB0),epsilon)||
                    AxisSeparates(a,b,math.cross(edgeA2,edgeB1),epsilon)||
                    AxisSeparates(a,b,math.cross(edgeA2,edgeB2),epsilon))
                  return false;
                 //  Eixos adicionais para separar triângulos coplanares.
                 if(AxisSeparates(a,b,math.cross(normalA,edgeA0),epsilon)||
                    AxisSeparates(a,b,math.cross(normalA,edgeA1),epsilon)||
                    AxisSeparates(a,b,math.cross(normalA,edgeA2),epsilon)||
                    AxisSeparates(a,b,math.cross(normalA,edgeB0),epsilon)||
                    AxisSeparates(a,b,math.cross(normalA,edgeB1),epsilon)||
                    AxisSeparates(a,b,math.cross(normalA,edgeB2),epsilon))
                  return false;
                 return true;
                }
                static bool AxisSeparates(
                 BoundingVolumeHierarchyTriangle a,
                 BoundingVolumeHierarchyTriangle b,
                 float3 axis,
                 float epsilon
                ){
                 float axisLengthSq=math.lengthsq(axis);
                 //  Eixo degenerado: não separa.
                 if(axisLengthSq<=1e-20f)
                  return false;
                 axis*=math.rsqrt(axisLengthSq);
                 //  A origem é deslocada para a.a para reduzir
                 // a influência de coordenadas absolutas grandes.
                 float3 a0=float3.zero;
                 float3 a1=a.b-a.a;
                 float3 a2=a.c-a.a;
                 float3 b0=b.a-a.a;
                 float3 b1=b.b-a.a;
                 float3 b2=b.c-a.a;
                 float pA0=math.dot(a0,axis);
                 float pA1=math.dot(a1,axis);
                 float pA2=math.dot(a2,axis);
                 float pB0=math.dot(b0,axis);
                 float pB1=math.dot(b1,axis);
                 float pB2=math.dot(b2,axis);
                 float minA=math.min(pA0,math.min(pA1,pA2));
                 float maxA=math.max(pA0,math.max(pA1,pA2));
                 float minB=math.min(pB0,math.min(pB1,pB2));
                 float maxB=math.max(pB0,math.max(pB1,pB2));
                 return maxA<minB-epsilon||
                        maxB<minA-epsilon;
                }
                internal struct BoundingVolumeHierarchyNodePair{
                 internal int colliderNode;
                 internal int candidateNode;
                }
            }
        }
    }
}