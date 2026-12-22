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
using static AKCondinoO.SimObjects.SimObjectPhysics.OverlapNonAllocNarrowphaseNonConvexMeshJob.MeshData;
namespace AKCondinoO.SimObjects{
    internal partial class SimObjectPhysics{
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
             nativeData.OnDispose();
              colliderSnapshot  =default;
             candidateInstanceId=default;
             candidateSnapshot  =default;
              colliderSharedMeshData=null;
             candidateSharedMeshData=null;
             scheduled=false;
             queued   =false;
             pending  =false;
             dirty    =false;
             overlapTest=null;
            }
         internal OverlapTest overlapTest;
         internal bool dirty;
         internal bool pending;
         internal bool queued;
         internal bool scheduled;
         internal TransformSnapshot  colliderSnapshot;
         internal int candidateInstanceId;
         internal TransformSnapshot candidateSnapshot;
         internal SharedMeshData  colliderSharedMeshData;
         internal SharedMeshData candidateSharedMeshData;
            internal class MeshData{
             internal int vertexCount;
             internal int indexCount;
             internal int vertexStride;
             internal int positionOffset;
             internal int positionStream;
             internal int positionDimension;
             internal VertexAttributeFormat positionFormat;
             internal IndexFormat indexFormat;
             internal SubMesh[]subMeshes=new SubMesh[0];
                internal struct SubMesh{
                 internal int indexStart;
                 internal int indexCount;
                 internal int baseVertex;
                }
                internal void OnDispose(){
                 vertexCount      =default;
                 indexCount       =default;
                 vertexStride     =default;
                 positionOffset   =default;
                 positionStream   =default;
                 positionDimension=default;
                 positionFormat   =default;
                 indexFormat      =default;
                 Array.Clear(subMeshes,0,subMeshes.Length);
                }
            }
         internal readonly NativeData nativeData=new();
            internal sealed class NativeData{
             internal NativeReference<bool>result;
                internal void OnDispose(){
                 if(result.IsCreated)result.Dispose();
                 result=default;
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
             [ReadOnly]internal NativeArray<BoundingVolumeHierarchyTriangle> colliderTriangles;
             [ReadOnly]internal NativeArray<BoundingVolumeHierarchyTriangle>candidateTriangles;
             [ReadOnly]internal NativeArray<BoundingVolumeHierarchyNode> colliderNodes;
             [ReadOnly]internal NativeArray<BoundingVolumeHierarchyNode>candidateNodes;
             [ReadOnly]internal NativeArray<int> colliderTriangleIndices;
             [ReadOnly]internal NativeArray<int>candidateTriangleIndices;
             internal NativeReference<bool>result;
                public void Execute(){
                 result.Value=true;
                 float4x4 candidateToCollider=math.mul(
                  collider.worldToLocal,
                  candidate.localToWorld
                 );
                 result.Value=TryFindTriangleIntersections(
                  colliderNodes,
                  candidateNodes,
                  colliderTriangles,
                  candidateTriangles,
                  colliderTriangleIndices,
                  candidateTriangleIndices,
                  candidateToCollider
                 );
                }
                static bool TryFindTriangleIntersections(
                 NativeArray<BoundingVolumeHierarchyNode>colliderNodes,
                 NativeArray<BoundingVolumeHierarchyNode>candidateNodes,
                 NativeArray<BoundingVolumeHierarchyTriangle>colliderTriangles,
                 NativeArray<BoundingVolumeHierarchyTriangle>candidateTriangles,
                 NativeArray<int>colliderTriangleIndices,
                 NativeArray<int>candidateTriangleIndices,
                 float4x4 candidateToCollider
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
                   TransformAabb(
                    candidateNode.min,
                    candidateNode.max,
                    candidateToCollider,
                    out float3 candidateMin,
                    out float3 candidateMax
                   );
                   if(!AabbOverlaps(
                     colliderNode.min,
                     colliderNode.max,
                     candidateMin,
                     candidateMax
                   ))
                    continue;
                   bool colliderLeaf=colliderNode.triangleCount>0;
                   bool candidateLeaf=candidateNode.triangleCount>0;
                   if(colliderLeaf&&candidateLeaf){
                    for(int j=candidateNode.firstTriangle;
                        j<candidateNode.firstTriangle+candidateNode.triangleCount;
                        ++j){
                     var triangleB=candidateTriangles[candidateTriangleIndices[j]];
                     triangleB.a=math.transform(candidateToCollider,triangleB.a);
                     triangleB.b=math.transform(candidateToCollider,triangleB.b);
                     triangleB.c=math.transform(candidateToCollider,triangleB.c);
                     for(int i=colliderNode.firstTriangle;
                         i<colliderNode.firstTriangle+colliderNode.triangleCount;
                         ++i){
                      var triangleA=colliderTriangles[colliderTriangleIndices[i]];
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
                internal struct BoundingVolumeHierarchyNodePair{
                 internal int colliderNode;
                 internal int candidateNode;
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
                static void TransformAabb(
                 float3 min,
                 float3 max,
                 float4x4 matrix,
                 out float3 transformedMin,
                 out float3 transformedMax
                ){
                 transformedMin=new(float.PositiveInfinity);
                 transformedMax=new(float.NegativeInfinity);
                 for(int i=0;i<8;++i){
                  float3 corner=new(
                   (i&1)==0?min.x:max.x,
                   (i&2)==0?min.y:max.y,
                   (i&4)==0?min.z:max.z
                  );
                  corner=math.transform(matrix,corner);
                  transformedMin=math.min(transformedMin,corner);
                  transformedMax=math.max(transformedMax,corner);
                 }
                }
                internal static bool TryExtractTriangles(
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
                internal static bool TryBuildBoundingVolumeHierarchy(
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
            }
        }
    }
}