using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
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
    }
}