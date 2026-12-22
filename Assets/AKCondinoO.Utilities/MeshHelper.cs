using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using static AKCondinoO.Utilities.MeshHelper.MeshProperties;
namespace AKCondinoO.Utilities{
    internal static class MeshHelper{
        internal static Mesh BuildColliderMeshFromSubMeshes(Mesh source,int[]subMeshes,out Bounds tightBounds){
         var mesh=new Mesh();
         mesh.vertices=source.vertices;
         if(source.normals!=null&&source.normals.Length>0)
          mesh.normals=source.normals;
         if(source.uv!=null&&source.uv.Length>0)
          mesh.uv=source.uv;
         List<int>triangles=new List<int>();
         foreach(var subMeshIndex in subMeshes){
          if(subMeshIndex<0||subMeshIndex>=source.subMeshCount)
           continue;
          triangles.AddRange(source.GetTriangles(subMeshIndex));
         }
         mesh.SetTriangles(triangles,0);
         mesh.RecalculateBounds();
         tightBounds=CalculateTightBounds(triangles,mesh.vertices);
         return mesh;
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static Bounds CalculateTightBounds(List<int>triangles,Vector3[]vertices){
         if(triangles.Count==0){
          return new Bounds();
         }
         Vector3 min=vertices[triangles[0]];
         Vector3 max=min;
         for(int i=1;i<triangles.Count;i++){
          Vector3 v=vertices[triangles[i]];
          min=Vector3.Min(min,v);
          max=Vector3.Max(max,v);
         }
         Bounds bounds=new();
         bounds.SetMinMax(min,max);
         return bounds;
        }
        internal class MeshDescription{
         internal Mesh mesh;
         internal MeshProperties properties=new();
         internal MeshNativeData nativeData=new();
         internal void Dispose(){
          properties.OnDispose();
          nativeData.OnDispose();
          mesh=null;
         }
        }
        internal class MeshProperties{
         internal int vertexCount;
         internal int indexCount;
         internal int vertexStride;
         internal int positionOffset;
         internal int positionStream;
         internal int positionDimension;
         internal VertexAttributeFormat positionFormat;
         internal IndexFormat indexFormat;
         internal SubMeshDefinition[]subMeshes=new SubMeshDefinition[0];
            internal struct SubMeshDefinition{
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
        internal sealed class MeshNativeData{
         internal Mesh.MeshDataArray meshDataArray;
         internal bool hasMeshDataArray;
         internal NativeArray<byte  >vertices;
         internal NativeArray<ushort>indices16;
         internal NativeArray<int   >indices32;
         internal bool ownsIndices16;
         internal bool ownsIndices32;
         internal NativeArray<SubMeshDefinition>subMeshes;
         internal NativeArray<BoundingVolumeHierarchyTriangle>triangles;
         internal NativeArray<BoundingVolumeHierarchyNode>nodes;
         internal NativeArray<int>triangleIndices;
            internal void OnDispose(){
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
             if(triangles.IsCreated)triangles.Dispose();
             if(nodes.IsCreated)nodes.Dispose();
             if(triangleIndices.IsCreated)triangleIndices.Dispose();
             triangles=default;
             nodes=default;
             triangleIndices=default;
            }
        }
        internal static bool TryGetMeshData(
         Mesh.MeshData meshData,
         MeshProperties data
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
          data.subMeshes[i]=new SubMeshDefinition{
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
        internal static bool TryGetMeshBuffers(
         Mesh.MeshData meshData,
         MeshProperties data,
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
        internal static bool TryBuildSharedMeshBoundingVolumeHierarchy(MeshDescription data){
         using var triangles=new NativeList<BoundingVolumeHierarchyTriangle>(Allocator.TempJob);
         using var nodes=new NativeList<BoundingVolumeHierarchyNode>(Allocator.TempJob);
         using var triangleIndices=new NativeList<int>(Allocator.TempJob);
         var mesh=data.properties;
         var runtimeMesh=new MeshPropertiesSnapshot{
          vertexCount=mesh.vertexCount,
          indexCount=mesh.indexCount,
          vertexStride=mesh.vertexStride,
          positionOffset=mesh.positionOffset,
          positionDimension=mesh.positionDimension,
          positionFormat=mesh.positionFormat,
          indexFormat=mesh.indexFormat
         };
         if(!TryExtractTriangles(
          runtimeMesh,
          data.nativeData.vertices,
          data.nativeData.indices16,
          data.nativeData.indices32,
          data.nativeData.subMeshes,
          float4x4.identity,
          triangles
         ))
          return false;
         if(!TryBuildBoundingVolumeHierarchy(
          triangles,
          nodes,
          triangleIndices
         ))
          return false;
         data.nativeData.triangles=new NativeArray<BoundingVolumeHierarchyTriangle>(
          triangles.AsArray(),
          Allocator.Persistent
         );
         data.nativeData.nodes=new NativeArray<BoundingVolumeHierarchyNode>(
          nodes.AsArray(),
          Allocator.Persistent
         );
         data.nativeData.triangleIndices=new NativeArray<int>(
          triangleIndices.AsArray(),
          Allocator.Persistent
         );
         return true;
        }
        internal static bool TryExtractTriangles(
         MeshPropertiesSnapshot mesh,
         NativeArray<byte>vertices,
         NativeArray<ushort>indices16,
         NativeArray<int>indices32,
         NativeArray<SubMeshDefinition>subMeshes,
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
        internal struct MeshPropertiesSnapshot{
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
         MeshPropertiesSnapshot mesh,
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