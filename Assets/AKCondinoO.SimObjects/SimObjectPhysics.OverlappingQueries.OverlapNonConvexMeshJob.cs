using AKCondinoO.Utilities;
using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using static AKCondinoO.SimObjects.SimObjectCollisionController.Overlappings;
using static AKCondinoO.Utilities.MeshHelper;
namespace AKCondinoO.SimObjects{
    internal partial class SimObjectPhysics{
        internal partial class OverlappingQueries{
            internal class OverlapNonConvexMeshJob{
             internal static readonly Utilities.ObjectPool<OverlapNonConvexMeshJob>pool=
              Pool.GetPool<OverlapNonConvexMeshJob>(
               "",
               ()=>new(),
               (OverlapNonConvexMeshJob item)=>{item.Dispose();},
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
                 query=null;
                }
             internal OverlapQuery query;
             internal bool dirty;
             internal bool pending;
             internal bool queued;
             internal bool scheduled;
             internal TransformSnapshot  colliderSnapshot;
             internal EntityId candidateInstanceId;
             internal TransformSnapshot candidateSnapshot;
             internal MeshDescription  colliderSharedMeshData;
             internal MeshDescription candidateSharedMeshData;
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
                 internal MeshPropertiesSnapshot collider;
                 internal MeshPropertiesSnapshot candidate;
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
                }
            }
        }
    }
}