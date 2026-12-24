using AKCondinoO.Bootstrap;
using AKCondinoO.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using static AKCondinoO.SimObjects.SimObjectCollisionVolumeDefinition;
using static AKCondinoO.Utilities.MeshHelper;
using static AKCondinoO.Utilities.MeshHelper.MeshProperties;
namespace AKCondinoO.SimObjects{
    internal partial class SimObjectPhysics{
     internal readonly SimObjectManager manager;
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
         overlappingQueries=new(this);
        }
        internal int GetLayerMask(VolumeCategory category){
         return settingsByCategory.TryGetValue(category,out var categoryPhysicsSettings)?categoryPhysicsSettings.layerMask:0;
        }
        internal QueryTriggerInteraction GetQueryTriggerInteraction(VolumeCategory category){
         return settingsByCategory.TryGetValue(category,out var categoryPhysicsSettings)?categoryPhysicsSettings.queryTriggerInteraction:QueryTriggerInteraction.Ignore;
        }
        internal struct TransformSnapshot{
         internal bool initialized;
         internal Matrix4x4 localToWorldMatrix;
         internal TransformSnapshot(Transform transform){
          localToWorldMatrix=transform.localToWorldMatrix;
          initialized=true;
         }
         internal bool HasChanged(Transform transform){
          return!initialized||!localToWorldMatrix.Equals(transform.localToWorldMatrix);
         }
        }
        internal void OnShutdown(){
         overlappingQueries.OnShutdown();
         foreach(var pair in sharedMeshDescriptionByMesh)
          pair.Value.Dispose();
         sharedMeshDescriptionByMesh.Clear();
        }
        internal void OnManualUpdate(){
         overlappingQueries.JobRunner();
        }
     internal readonly Dictionary<Mesh,MeshDescription>sharedMeshDescriptionByMesh=new();
        internal MeshDescription GetSharedMeshData(Mesh mesh){
         if(mesh==null)return null;
         if(sharedMeshDescriptionByMesh.TryGetValue(mesh,out var data))
          return data;
         data=BuildSharedMeshData(mesh);
         if(data==null)return null;
         sharedMeshDescriptionByMesh.Add(mesh,data);
         return data;
        }
     internal Mesh[]meshes=new Mesh[1];
        MeshDescription BuildSharedMeshData(Mesh mesh){
         var data=new MeshDescription{
          mesh=mesh
         };
         try{
          meshes[0]=mesh;
          var nativeData=data.nativeData;
          nativeData.meshDataArray=Mesh.AcquireReadOnlyMeshData(meshes);
          nativeData.hasMeshDataArray=true;
          var meshData=nativeData.meshDataArray[0];
          if(!MeshHelper.TryGetMeshData(meshData,data.properties))
           throw new InvalidOperationException("'invalid mesh data.'");
          if(!MeshHelper.TryGetMeshBuffers(
           meshData,
           data.properties,
           out nativeData.vertices,
           out nativeData.indices16,
           out nativeData.indices32
          ))
           throw new InvalidOperationException("'invalid mesh buffers.'");
          if(data.properties.indexFormat==IndexFormat.UInt16)
           nativeData.ownsIndices32=true;
          else
           nativeData.ownsIndices16=true;
          data.nativeData.subMeshes=new NativeArray<SubMeshDefinition>(
           data.properties.subMeshes,
           Allocator.Persistent
          );
          if(!MeshHelper.TryBuildSharedMeshBoundingVolumeHierarchy(data))
           throw new InvalidOperationException("'failed to build shared mesh bvh.'");
          return data;
         }catch(Exception exception){
          Logs.Error("'failed to build shared mesh data:"+mesh.name+"';"+exception);
          data.Dispose();
          return null;
         }
        }
    }
}