using AKCondinoO.Bootstrap;
using AKCondinoO.PersistentData;
using AKCondinoO.SimActors;
using AKCondinoO.SimActors.SimInteractions;
using AKCondinoO.Utilities;
using AKCondinoO.World;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.AI;
using static AKCondinoO.World.WorldChunkManagerConst;
namespace AKCondinoO.SimObjects{
    internal partial class SimObject:PoolableMonoBehaviour{
     internal Type simObjectType=>type??=GetType();private Type type;
     [SerializeField]internal string variant;
     [SerializeField]internal bool useInstancedRendering=false;
     [SerializeField]internal bool useBoundsForNavMesh=false;
     [SerializeField]internal bool createNavMeshSource=false;
     [SerializeField]internal GameObject meshPrefab;
     internal GroundingPlane groundingPlane;
     [SerializeField]internal int[]useMeshObjectSubMeshesForCollider;
     [SerializeField]internal GameObject simObjectSkeletonComponents;
     [SerializeField]internal GameObject simObjectRendererComponents;
     [SerializeField]internal GameObject simObjectCollisionComponents;
     [SerializeField]internal GameObject simObjectAIComponents;
     [SerializeField]internal Transform simObjectPartsRoot;
     [SerializeField]internal Transform simObjectSlotsRoot;
     internal MeshRenderer simObjectMeshRenderer;
     internal MeshFilter   simObjectMeshFilter;
     internal SkinnedMeshRenderer simObjectSkinnedMeshRenderer;
     internal Transform armature;
     internal Transform[]bones=new Transform[0]{};
     internal readonly Dictionary<Transform,Transform>boneMap=new();
     internal Animator animator;
     internal SimObjectSkeleton simObjectSkeleton;
     internal SimObjectAnimatorController simObjectAnimatorController;
     internal SimObjectCollisionController simObjectCollisionController;
     internal Bounds worldBounds;
     internal NavMeshObstacle simObjectNavMeshObstacle;
     internal NavMeshBuildSource simObjectNavMeshSource;
     internal List<SimObjectPart>simObjectParts=new();
     internal List<InteractionSlot>simObjectSlots=new();
     internal bool doInitialization=true;
     internal ulong id;
     internal int instancedRenderingIndex=-1;
     internal SimObjectPersistentData persistentData;
     internal bool isGrounded;
        internal virtual void Awake(){
        }
        internal override void OnPooledShutdown(){
         OnShutdown();
         base.OnPooledShutdown();
        }
        internal void OnShutdown(){
         if((object)simObjectCollisionController!=null)
          simObjectCollisionController.OnShutdown();
        }
        internal virtual void OnSpawn(SimObjectPersistentData filePersistentData){
         persistentData=filePersistentData??RentPersistentData();
         UpdatePersistentData();
        }
        internal virtual SimObjectPersistentData RentPersistentData(){
         return SimObjectPersistentData.RentFor(simObjectType);
        }
        internal virtual void UpdatePersistentData(bool despawning=false){
         SimObjectManager.singleton.simObjectSaveSystem.OnSimObjectChanged(this,!despawning);
        }
        internal void OnDespawning(){
         UpdatePersistentData(true);
        }
        internal void OnChunkPooled(){
        }
        internal virtual void DynamicUpdate(){
         OnUpdate();
         JustUpdated();
        }
        internal virtual void LazyUpdate(){
         //Logs.Debug(()=>"'lazy update data'");
         if(id==0){
          return;
         }
         if(this==null){
          return;
         }
         OnUpdate();
         JustUpdated();
        }
        internal virtual void OnUpdate(){
         ValidateTransform();
         if(simObjectAnimatorController!=null)
          simObjectAnimatorController.OnUpdate();
         if(simObjectCollisionController!=null)
          simObjectCollisionController.OnUpdate();
        }
        internal virtual void JustUpdated(){
         doInitialization=false;
        }
     internal bool noGround;
        internal virtual void ValidateTransform(){
         if(transform.hasChanged){
          //Logs.Debug(()=>"'transform.hasChanged'");
          bool validate=true;
          if(simObjectCollisionController!=null){
           if(IsSimActor()){
            //  outro tipo de processamento
           }else{
            var physicsCollider=simObjectCollisionController.volumes[0].collider[0];
            if(physicsCollider.gameObject.activeInHierarchy){
             bool wasEnabled=physicsCollider.enabled;
             if(!physicsCollider.enabled){
              physicsCollider.enabled=true;
             }
             worldBounds=physicsCollider.bounds;
             physicsCollider.enabled=wasEnabled;
             validate&=simObjectCollisionController.OnValidateTransform();
            }else{
             Logs.Error("tentativa de adquirir o bounds com objeto desativado");
             validate=false;
            }
           }
          }
          if(validate){
           OnTransformValidation();
          }
          transform.hasChanged=false;
         }
        }
        internal void OnTransformValidation(){
         OnPositionChanged();
        }
        internal void OnPositionChanged(){
         var manager=SimObjectManager.singleton;
         noGround=false;
         if(!HasGroundBelow(transform.position,Height)){
          nextFindGroundTime=Time.time+1f;
          noGround=true;
         }
         UpdateGroundedState();
         if(instancedRenderingIndex>=0){
          manager.instancedRendering.UpdateInstance((simObjectType,variant),instancedRenderingIndex);
         }
         UpdateNavMeshSource();
        }
        internal void UpdateNavMeshSource(){
         if(createNavMeshSource){
          Logs.Debug(()=>"'update simObjectNavMeshSource':"+name+";transform:"+transform.position+","+transform.rotation+","+transform.localScale);
          simObjectNavMeshSource.transform=simObjectCollisionComponents.transform.localToWorldMatrix;
          var cCoord=vecPosTocCoord(transform.position);
          if(WorldChunkManager.singleton.HasRef(cCoord,out var cRef)){
           foreach(var zone in cRef){
            WorldChunkManager.singleton.navMeshProvider.OnSimObjectPositionChanged(zone,this);
           }
          }
         }
        }
        internal void OnClusteredNotifySource(NavMeshCluster navMeshCluster){
         Logs.Debug(()=>"'OnClusteredNotifySource':'sim object':"+id);
        }
     internal float nextFindGroundTime;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal virtual void TryWakeUp(){
         if(noGround){
          if(Time.time>=nextFindGroundTime){
           nextFindGroundTime=Time.time+1f;
           Logs.Debug(()=>"'try to find ground'");
           if(HasGroundBelow(transform.position,Height)){
            noGround=false;
            UpdateGroundedState();
           }
          }
         }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal virtual bool HasGroundBelow(Vector3 origin,float maxDistance){
         return Physics.Raycast(
          origin,
          Vector3.down,
          maxDistance,
          WorldChunkManager.singleton.terrainLayerMask,
          QueryTriggerInteraction.Ignore
         );
        }
        internal virtual void UpdateGroundedState(){
         if(IsSimObjectStatic()){
          isGrounded=true;
         }
        }
     internal SimObjectLocation safeLocation;
        internal struct SimObjectLocation{
         internal bool isSafe;
         internal Vector3 position;
         internal Quaternion rotation;
         internal Vector3 scale;
        }
        internal bool IsSimObjectStatic(){
         return IsSimObjectStatic(simObjectType);
        }
        internal static bool IsSimObjectStatic(Type type){
         return typeof(SimObjectStatic).IsAssignableFrom(type);
        }
        internal bool IsSimActor(){
         return IsSimActor(simObjectType);
        }
        internal static bool IsSimActor(Type type){
         return typeof(SimActor).IsAssignableFrom(type);
        }
        #if UNITY_EDITOR
            void OnDrawGizmosSelected(){
             if(simObjectMeshRenderer!=null){
              DrawGizmos.Bounds(simObjectMeshRenderer.bounds,Color.gray);
             }
            }
        #endif
    }
}