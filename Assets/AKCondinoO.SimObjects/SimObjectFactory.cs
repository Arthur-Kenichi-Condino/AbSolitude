using AKCondinoO.Bootstrap;
using AKCondinoO.PersistentData;
using AKCondinoO.SimActors.SimInteractions;
using AKCondinoO.SimObjects.StateMachines;
using AKCondinoO.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;
namespace AKCondinoO.SimObjects{
    internal abstract class SimObjectFactoryBase{
     internal abstract SimObjectPoolBase pool{get;}
     internal abstract Bounds colliderBounds{get;}
        internal abstract void Destroy(bool destroy=false);
        internal abstract SimObject Spawn(SimObjectSpawn item,SimObjectPersistentData persistentData);
        internal abstract void Despawn(SimObject simObject);
    }
    internal class SimObjectFactory<T>:SimObjectFactoryBase where T:SimObject{
     protected readonly SimObjectPool<T>factoryPool;
     internal override SimObjectPoolBase pool=>factoryPool;
     private GameObject   prefabMeshObject  ;
     private MeshRenderer prefabMeshRenderer;
     private MeshFilter   prefabMeshFilter  ;
     private GroundingPlane groundingPlane;
     private SkinnedMeshRenderer prefabSkinnedMeshRenderer;
     private Animator prefabAnimator;
     internal SimObjectSkeletonResolver prefabSkeletonResolver;
     private SimObjectAnimatorController prefabAnimatorController;
     private SimObjectCollisionController prefabCollisionController;
     private Mesh colliderMesh;
     private Mesh skinnedMeshCollider;
     internal Bounds factoryColliderBounds;
     internal override Bounds colliderBounds=>factoryColliderBounds;
     private StateDefinition[]stateDefinitions;
     private SimObjectPartData[]partsData;
     struct SimObjectPartData{
      public SimObjectPart partPrefab    ;
      public GameObject    partMeshPrefab;
      public MeshRenderer  prefabRenderer;
      public MeshFilter    prefabFilter  ;
      public Mesh colliderMesh;
      public StateDefinition[]partStateDefinitions;
     }
     private InteractionSlot[]slotPrefabs;
     internal T prefab=>(T)factoryPool.prefab;
     internal(Type type,string variant)spawnKey=>(prefab.simObjectType,prefab.variant);
        internal SimObjectFactory(T prefab,Transform parent=null){
         var manager=SimObjectManager.singleton;
         factoryPool=new(prefab,parent);
         var type=prefab.simObjectType;
         var variant=prefab.variant;
         if(prefab.meshPrefab!=null){
          prefabMeshObject  =prefab.meshPrefab;
          prefabMeshRenderer=prefab.meshPrefab.GetComponent<MeshRenderer>();
          prefabMeshFilter  =prefab.meshPrefab.GetComponent<MeshFilter  >();
          groundingPlane=prefabMeshObject.GetComponentInChildren<GroundingPlane>(true);
          if(groundingPlane!=null){
           Logs.Debug(()=>"'groundingPlane':"+groundingPlane.transform.localPosition+";'prefab.meshPrefab':"+prefab.meshPrefab.transform.position);
           prefab.groundingPlane=groundingPlane;
           groundingPlane.groundOffset=groundingPlane.transform.position.y;
           Logs.Debug(()=>"'groundOffset':"+groundingPlane.groundOffset);
          }
          if(prefabMeshRenderer!=null&&TryGetMesh(prefabMeshFilter,out Mesh mesh)){
           Logs.Debug(()=>"mesh.name:"+mesh.name);
           if(prefab.useInstancedRendering){
            manager.instancedRendering.RegisterType((type,variant),mesh,prefabMeshRenderer.sharedMaterials,prefab.meshPrefab.layer);
           }
           colliderMesh=BuildColliderIfNeeded(
            mesh,
            prefab.useMeshObjectSubMeshesForCollider,
            out factoryColliderBounds
           );
          }
          prefabSkinnedMeshRenderer=prefabMeshObject.GetComponentInChildren<SkinnedMeshRenderer>();
          if(prefabSkinnedMeshRenderer!=null){
           Logs.Debug(()=>"'this prefab uses SkinnedMeshRenderer and may contain animations':"+prefabMeshObject);
           prefabAnimator=prefabMeshObject.GetComponent<Animator>();
           if(prefabAnimator!=null){
            prefabSkeletonResolver=prefabMeshObject.GetComponentInChildren<SimObjectSkeletonResolver>();
            if(prefabSkeletonResolver!=null){
             prefabSkeletonResolver.Resolve();
            }
            prefabAnimatorController=prefabMeshObject.GetComponentInChildren<SimObjectAnimatorController>();
           }
           TryGetSkinnedMesh(prefabMeshObject,prefabSkinnedMeshRenderer,prefabAnimator,prefabAnimatorController,out skinnedMeshCollider);
          }
          prefabCollisionController=prefabMeshObject.GetComponentInChildren<SimObjectCollisionController>();
          if(prefabCollisionController!=null){
           Logs.Debug(()=>"'this prefab has a SimObjectCollisionController':"+prefabMeshObject);
          }
          var stateDefinitionComponents=prefabMeshObject.GetComponentsInChildren<StateDefinition>();
          stateDefinitions=stateDefinitionComponents.Where(s=>s.transform.parent==prefabMeshObject.transform).ToArray();
          var partPrefabs=prefabMeshObject.GetComponentsInChildren<SimObjectPart>();
          partsData=new SimObjectPartData[partPrefabs.Length];
          for(int i=0;i<partsData.Length;i++){
           var partPrefab=partPrefabs[i];
           var partMeshPrefab=partPrefab.transform.parent.gameObject;
           var partData=new SimObjectPartData(){
            partPrefab    =partPrefab,
            partMeshPrefab=partMeshPrefab,
            prefabRenderer=partMeshPrefab.GetComponent<MeshRenderer>(),
            prefabFilter=  partMeshPrefab.GetComponent<MeshFilter  >(),
           };
           if(TryGetMesh(partData.prefabFilter,out Mesh partMesh)){
            partData.colliderMesh=BuildColliderIfNeeded(
             partMesh,
             partPrefab.usePartMeshSubMeshesForCollider,
             out factoryColliderBounds
            );
           }
           partData.partStateDefinitions=stateDefinitionComponents.Where(s=>s.transform.parent==partPrefab.transform).ToArray();
           partsData[i]=partData;
          }
          for(int i=0;i<stateDefinitionComponents.Length;i++){
           var stateDefinition=stateDefinitionComponents[i];
           stateDefinition.RegisterState();
          }
          slotPrefabs=prefabMeshObject.GetComponentsInChildren<InteractionSlot>();
         }
        }
        private static bool TryGetMesh(MeshFilter filter,out Mesh mesh){
         mesh=filter!=null?filter.sharedMesh:null;
         return mesh!=null;
        }
        private static Mesh BuildColliderIfNeeded(
         Mesh mesh,
         int[]subMeshes,
         out Bounds tightBounds
        ){
         tightBounds=new();
         if(mesh==null||subMeshes==null||subMeshes.Length<=0)return null;
         return MeshHelper.BuildColliderMeshFromSubMeshes(mesh,subMeshes,out tightBounds);
        }
        private static bool TryGetSkinnedMesh(
         GameObject prefabRoot,
         SkinnedMeshRenderer renderer,
         Animator animator,
         SimObjectAnimatorController controller,
         out Mesh mesh
        ){
         mesh=null;
         if(renderer==null||animator==null||controller==null)return false;
         GameObject instance=null;
         instance=GameObject.Instantiate(prefabRoot);
         instance.name=prefabRoot.name+".PhysicsBake";
         instance.SetActive(true);
         var instanceRenderer=instance.GetComponentInChildren<SkinnedMeshRenderer>();
         var instanceAnimator=instance.GetComponent<Animator>();
         instanceAnimator.enabled=true;
         instanceAnimator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
         instanceAnimator.Rebind();
         int defaultStateHash=Animator.StringToHash(
          controller.motionsConfigurationScriptableObject.defaultAnimatorLayer+
          "."+
          controller.motionsConfigurationScriptableObject.defaultAnimatorStateOrBlendTree
         );
         int layerIndex=instanceAnimator.GetLayerIndex(controller.motionsConfigurationScriptableObject.defaultAnimatorLayer);
         instanceAnimator.Play(defaultStateHash,layerIndex,controller.motionsConfigurationScriptableObject.defaultSimMotionTime);
         instanceAnimator.Update(0f);
         mesh=new Mesh{
          name=instanceRenderer.sharedMesh.name+".PhysicsCollider"
         };
         instanceRenderer.BakeMesh(mesh);
         GameObject.Destroy(instance);
         return true;
        }
        internal override void Destroy(bool destroy=false){
         DestroyFactory(destroy);
        }
        protected virtual void DestroyFactory(bool destroy=false){
         factoryPool.Destroy(destroy);
         prefabMeshObject  =null;
         prefabMeshRenderer=null;
         prefabMeshFilter  =null;
         if(colliderMesh!=null){
          GameObject.Destroy(colliderMesh);colliderMesh=null;
         }
         if(skinnedMeshCollider!=null){
          GameObject.Destroy(skinnedMeshCollider);skinnedMeshCollider=null;
         }
         if(partsData!=null){
          for(int i=0;i<partsData.Length;i++){
           var partData=partsData[i];
           if(partData.colliderMesh!=null){
            GameObject.Destroy(partData.colliderMesh);
           }
          }
         }
        }
        internal override SimObject Spawn(SimObjectSpawn item,SimObjectPersistentData persistentData){
         return SpawnSimObject(item,persistentData);
        }
        protected virtual SimObject SpawnSimObject(SimObjectSpawn item,SimObjectPersistentData persistentData){
         var manager=SimObjectManager.singleton;
         if(prefab.IsSimObjectStatic()){
          if(manager.simStaticObjects[spawnKey].TryGetValue(item.id,out _)){
           Logs.Debug(()=>"'sim static object already spawned':item.id:"+item.id);
           OnCancel(item,persistentData);
           return null;
          }
         }else if(prefab.IsSimActor()){
          if(manager.sims[spawnKey].TryGetValue(item.id,out _)){
           Logs.Debug(()=>"'sim already spawned':item.id:"+item.id);
           OnCancel(item,persistentData);
           return null;
          }
         }else{
          if(manager.simObjects[spawnKey].TryGetValue(item.id,out _)){
           Logs.Debug(()=>"'sim object already spawned':item.id:"+item.id);
           OnCancel(item,persistentData);
           return null;
          }
         }
         T simObject=factoryPool.Rent();
         simObject.doInitialization=true;
         simObject.groundingPlane=groundingPlane;
         if(simObject.groundingPlane!=null){
          //Logs.Debug(()=>"simObject.groundingPlane.groundOffset:"+simObject.groundingPlane.groundOffset);
         }
         AssignId(simObject,item.id);
         SetupSimObject(simObject);
         if(persistentData==null){
          simObject.transform.position=item.position;
          simObject.transform.rotation=item.rotation;
          simObject.transform.localScale=item.scale;
         }else{
          persistentData.ApplyTo(simObject);
         }
         simObject.transform.localScale=Vector3.Max(simObject.transform.localScale,Vector3.one*1e-6f);
         simObject.transform.hasChanged=true;
         simObject.OnSpawn(persistentData);
         manager.OnSpawn(simObject);
         return simObject;
        }
        protected virtual void OnCancel(SimObjectSpawn item,SimObjectPersistentData persistentData){
         if(persistentData!=null){
          SimObjectPersistentData.Return(persistentData.GetType(),persistentData);
         }
        }
        private void AssignId(T simObject,ulong id=0){
         var manager=SimObjectManager.singleton;
         if(id>0){
          simObject.id=id;
         }else{
          simObject.id=manager.simIds.Next((simObject.simObjectType,simObject.variant));
         }
        }
        private void ReturnId(T simObject){
         Logs.Warning("'não implementado ainda'");
         simObject.id=0;
        }
        internal void SetupSimObject(T simObject){
         if(simObject is IInteractable interactable){
          if(interactable.stateMachine==null){
           interactable.BuildStateMachine(interactable,stateDefinitions);
          }
         }
         if(!RegisterForInstancedRendering(simObject)){
          SetupRenderer(simObject);
         }
         SetupCollider(simObject);
         SetupAI(simObject);
         SetupAllParts(simObject);
         SetupAllSlots(simObject);
        }
        private bool RegisterForInstancedRendering(T simObject){
         var manager=SimObjectManager.singleton;
         if(simObject.useInstancedRendering){
          var index=manager.instancedRendering.AddInstance((simObject.simObjectType,simObject.variant),simObject);
          return index>=0;
         }
         return false;
        }
        private void SetupRenderer(T simObject){
         if(prefabMeshObject==null)return;
         CopyLocalTransform(
          prefabMeshObject.transform,
          simObject.simObjectRendererComponents.transform
         );
         if(prefabSkinnedMeshRenderer!=null){
          SetupSkinnedMeshRenderer(
           simObject.simObjectRendererComponents.transform,
           ref simObject.simObjectSkinnedMeshRenderer,
           prefabSkinnedMeshRenderer,ref simObject.bones,simObject.boneMap,ref simObject.armature
          );
          if(prefabAnimator!=null){
           Logs.Debug(()=>"'this prefab has an Animator':"+prefabAnimator);
           CloneAnimator(prefabAnimator,ref simObject.animator,simObject.simObjectRendererComponents.transform);
           if(prefabSkeletonResolver!=null){
            CopyLocalTransform(
             prefabMeshObject.transform,
             simObject.simObjectSkeletonComponents.transform
            );
            Logs.Debug(()=>"'this prefab has SimObjectSkeletonResolver for interactions':"+prefabSkeletonResolver);
            SetupSkeletonResolver(prefabSkeletonResolver,ref simObject.simObjectSkeleton,simObject.simObjectSkeletonComponents.transform,simObject);
           }
           if(prefabAnimatorController!=null){
            Logs.Debug(()=>"'this prefab has SimObjectAnimatorController for animations':"+prefabAnimatorController);
            SetupAnimatorController(prefabAnimatorController,ref simObject.simObjectAnimatorController,simObject.simObjectRendererComponents.transform,simObject);
           }
          }
         }else{
          SetupMeshRenderer(
           simObject.simObjectRendererComponents.transform,
           ref simObject.simObjectMeshRenderer,
           ref simObject.simObjectMeshFilter,
           prefabMeshRenderer,
           prefabMeshFilter
          );
         }
        }
        private static void SetupSkinnedMeshRenderer(
         Transform root,
         ref SkinnedMeshRenderer renderer,
         SkinnedMeshRenderer sourceRenderer,ref Transform[]targetBones,Dictionary<Transform,Transform>targetBoneMap,
         ref Transform armature
        ){
         if(renderer!=null)return;
         renderer=root.gameObject.AddComponent<SkinnedMeshRenderer>();
         if(sourceRenderer!=null){
          CopySkinnedMeshRendererProperties(sourceRenderer,renderer,root,ref targetBones,targetBoneMap,ref armature);
         }
        }
        private static void CopySkinnedMeshRendererProperties(SkinnedMeshRenderer source,SkinnedMeshRenderer target,Transform targetRoot,ref Transform[]targetBones,Dictionary<Transform,Transform>targetBoneMap,ref Transform armature){
         targetBoneMap.Clear();
         var sourceArmature=source.rootBone.parent;
         var targetArmature=CloneArmature(sourceArmature,targetRoot,targetBoneMap);
         armature=targetArmature;
         var sourceBones=source.bones;
         Array.Resize(ref targetBones,sourceBones.Length);
         for(int i=0;i<sourceBones.Length;i++){
          targetBones[i]=sourceBones[i]!=null?targetBoneMap[sourceBones[i]]:null;
         }
         target.sharedMesh                  =source.sharedMesh;
         target.sharedMaterials             =source.sharedMaterials;
         target.bones                       =targetBones;
         target.rootBone                    =targetBoneMap[source.rootBone];
         target.quality                     =source.quality;
         target.updateWhenOffscreen         =source.updateWhenOffscreen;
         target.skinnedMotionVectors        =source.skinnedMotionVectors;
         target.localBounds                 =source.localBounds;
         target.shadowCastingMode           =source.shadowCastingMode;
         target.receiveShadows              =source.receiveShadows;
         target.renderingLayerMask          =source.renderingLayerMask;
         target.lightProbeUsage             =source.lightProbeUsage;
         target.reflectionProbeUsage        =source.reflectionProbeUsage;
         target.probeAnchor=
          source.probeAnchor!=null&&targetBoneMap.TryGetValue(source.probeAnchor,out var anchor)
          ?anchor
          :null;
         if(target.probeAnchor==null&&source.probeAnchor!=null){
          target.probeAnchor=UnityEngine.Object.Instantiate(source.probeAnchor,targetRoot);
         }
         target.motionVectorGenerationMode  =source.motionVectorGenerationMode;
         target.allowOcclusionWhenDynamic   =source.allowOcclusionWhenDynamic;
         for(int i=0;i<source.sharedMesh.blendShapeCount;i++){
          target.SetBlendShapeWeight(i,source.GetBlendShapeWeight(i));
         }
        }
        private static Transform CloneArmature(
         Transform sourceArmature,
         Transform targetRoot,
         Dictionary<Transform,Transform>boneMap
        ){
         var clone=UnityEngine.Object.Instantiate(sourceArmature.gameObject,targetRoot);
         CloneArmatureHierarchy(sourceArmature,clone.transform,boneMap);
         return clone.transform;
        }
        private static void CloneArmatureHierarchy(
         Transform source,
         Transform target,
         Dictionary<Transform,Transform>boneMap
        ){
         target.name=source.name;
         boneMap.Add(source,target);
         for(int i=0;i<source.childCount;i++){
          CloneArmatureHierarchy(
           source.GetChild(i),
           target.GetChild(i),
           boneMap
          );
         }
        }
        private static void CloneAnimator(
         Animator source,
         ref Animator target,
         Transform targetRoot
        ){
         if(target!=null)return;
         target=targetRoot.gameObject.AddComponent<Animator>();
         target.runtimeAnimatorController  =source.runtimeAnimatorController;
         target.avatar                     =source.avatar;
         target.applyRootMotion            =source.applyRootMotion;
         target.updateMode                 =source.updateMode;
         target.cullingMode                =source.cullingMode;
         target.keepAnimatorStateOnDisable =source.keepAnimatorStateOnDisable;
         target.writeDefaultValuesOnDisable=source.writeDefaultValuesOnDisable;
        }
        internal void SetupSkeletonResolver(
         SimObjectSkeletonResolver source,
         ref SimObjectSkeleton target,
         Transform targetRoot,
         T simObject
        ){
         if(target!=null)return;
         target=targetRoot.AddComponent<SimObjectSkeleton>();
         target.Setup(simObject,prefabSkeletonResolver);
        }
        internal void SetupAnimatorController(
         SimObjectAnimatorController source,
         ref SimObjectAnimatorController target,
         Transform targetRoot,
         T simObject
        ){
         if(target!=null)return;
         target=UnityEngine.GameObject.Instantiate(source,targetRoot);
         var eventReceiver=targetRoot.AddComponent<SimObjectAnimatorEventReceiver>();
         target.Build(simObject,eventReceiver);
        }
        private static void SetupMeshRenderer(
         Transform root,
         ref MeshRenderer renderer,
         ref MeshFilter   filter,
         MeshRenderer sourceRenderer,
         MeshFilter   sourceFilter
        ){
         if(renderer!=null)return;
         renderer=root.gameObject.AddComponent<MeshRenderer>();
         filter  =root.gameObject.AddComponent<MeshFilter  >();
         if(sourceRenderer!=null&&TryGetMesh(sourceFilter,out var mesh)){
          filter.sharedMesh=mesh;
          CopyRendererProperties(sourceRenderer,renderer);
         }
        }
        private static void CopyRendererProperties(MeshRenderer source,MeshRenderer target){
         target.sharedMaterials     =source.sharedMaterials     ;
         target.shadowCastingMode   =source.shadowCastingMode   ;
         target.receiveShadows      =source.receiveShadows      ;
         target.renderingLayerMask  =source.renderingLayerMask  ;
         target.lightProbeUsage     =source.lightProbeUsage     ;
         target.reflectionProbeUsage=source.reflectionProbeUsage;
         target.probeAnchor         =source.probeAnchor         ;
         target.motionVectorGenerationMode=source.motionVectorGenerationMode;
        }
        private void SetupCollider(T simObject){
         if(prefabMeshObject==null)return;
         CopyLocalTransform(
          prefabMeshObject.transform,
          simObject.simObjectCollisionComponents.transform
         );
         SetupCollisionController(
          prefabCollisionController,ref simObject.simObjectCollisionController,simObject.simObjectCollisionComponents.transform,simObject
         );
         if(skinnedMeshCollider!=null){
          SetupSkinnedMeshCollider(
           simObject.simObjectCollisionComponents.transform,
           skinnedMeshCollider,
           ref simObject.simObjectCollisionController.volumes[0],
           simObject
          );
         }else if(colliderMesh!=null){
          SetupMeshCollider(
           simObject.simObjectCollisionComponents.transform,
           colliderMesh,
           ref simObject.simObjectCollisionController.volumes[0],
           simObject
          );
         }
         SetupCollisionVolumeDefault(simObject);
        }
        internal void SetupCollisionController(
         SimObjectCollisionController source,
         ref SimObjectCollisionController target,
         Transform targetRoot,
         T simObject
        ){
         if(target!=null)return;
         if(source==null){
          target=targetRoot.AddComponent<SimObjectCollisionController>();
         }else{
          target=UnityEngine.GameObject.Instantiate(source,targetRoot);
         }
         target.Build(simObject);
        }
        private static SimObjectCollisionVolume SetupSkinnedMeshCollider(
         Transform root,
         Mesh mesh,
         ref SimObjectCollisionVolume collisionVolume,
         T simObject,
         SimObjectPart part=null
        ){
         if(mesh==null||collisionVolume!=null)return collisionVolume;
         var collider=root.gameObject.AddComponent<MeshCollider>();
         var reference=collider.AddComponent<SimObjectReferenceComponent>();
         if(simObject!=null)
          reference.simObject=simObject;
         if(part!=null)
          reference.simObjectPart=part;
         collider.sharedMesh=mesh;
         collisionVolume=new(){
          collider=new Collider[1]{collider},isActive=true,
         };
         return collisionVolume;
        }
        private static SimObjectCollisionVolume SetupMeshCollider(
         Transform root,
         Mesh mesh,
         ref SimObjectCollisionVolume collisionVolume,
         T simObject,
         SimObjectPart part=null
        ){
         if(mesh==null||collisionVolume!=null)return collisionVolume;
         var collider=root.gameObject.AddComponent<MeshCollider>();
         var reference=collider.AddComponent<SimObjectReferenceComponent>();
         if(simObject!=null)
          reference.simObject=simObject;
         if(part!=null)
          reference.simObjectPart=part;
         collider.sharedMesh=mesh;
         collisionVolume=new(){
          collider=new Collider[1]{collider},isActive=true,
         };
         return collisionVolume;
        }
        private void SetupAI(T simObject){
         if(colliderMesh==null)return;
         CopyLocalTransform(
          prefabMeshObject.transform,
          simObject.simObjectAIComponents.transform
         );
         if(simObject.useBoundsForNavMesh){
          SetupNavMeshObstacle(
           simObject.simObjectAIComponents.transform,
           colliderMesh,
           ref simObject.simObjectNavMeshObstacle
          );
         }else if(simObject.createNavMeshSource){
          simObject.simObjectNavMeshSource=new(){
           transform=simObject.simObjectCollisionComponents.transform.localToWorldMatrix,//  ...deve ser atualizado sempre que o objeto é movido
           shape=NavMeshBuildSourceShape.Mesh,
           sourceObject=colliderMesh,
           component=simObject.simObjectCollisionController.volumes[0].collider[0],
           area=0,
          };
         }
        }
        private static NavMeshObstacle SetupNavMeshObstacle(
         Transform root,
         Mesh mesh,
         ref NavMeshObstacle obstacle
        ){
         if(mesh==null||obstacle!=null)return obstacle;
         obstacle=root.gameObject.AddComponent<NavMeshObstacle>();
         Bounds bounds=mesh.bounds;
         obstacle.shape=NavMeshObstacleShape.Box;
         obstacle.center=bounds.center;
         obstacle.size=bounds.size;
         obstacle.carving=true;
         obstacle.carveOnlyStationary=true;
         obstacle.carvingMoveThreshold=.001f;
         obstacle.carvingTimeToStationary=.01f;
         return obstacle;
        }
        internal void SetupCollisionVolumeDefault(
         T simObject
        ){
         var collisionController=simObject.simObjectCollisionController;
         if(collisionController==null||collisionController.volumes[0]==null){
          return;
         }
         collisionController.volumesById.Add(
          SimObjectCollisionController.collisionGroupPhysicalDefault,
          new Dictionary<string,SimObjectCollisionVolume>{
           [collisionController.volumes[0].volumeId]=collisionController.volumes[0]
          }
         );
         collisionController.OnSetupCollisionVolumeDefault();
        }
        private void SetupAllParts(T simObject){
         if(prefabMeshObject==null||simObject.simObjectParts.Count>0)return;
         CopyLocalTransform(
          prefabMeshObject.transform,
          simObject.simObjectPartsRoot
         );
         for(int i=0;i<partsData.Length;i++){
          var partData=partsData[i];
          var part=GameObject.Instantiate(partData.partPrefab);
          part.transform.SetParent(simObject.simObjectPartsRoot,false);
          part.BuildStateMachine(part,partData.partStateDefinitions);
          part.holder=simObject;
          CopyLocalTransform(
           partData.partMeshPrefab.transform,
           part.transform
          );
          SetupMeshRenderer(
           part.simObjectPartRendererComponents.transform,
           ref part.simObjectPartMeshRenderer,
           ref part.simObjectPartMeshFilter,
           partData.prefabRenderer,
           partData.prefabFilter
          );
          SetupMeshCollider(
           part.simObjectPartCollisionComponents.transform,
           partData.colliderMesh,
           ref part.simObjectPartCollisionVolume,
           simObject,
           part
          );
          simObject.simObjectParts.Add(part);
         }
        }
        private void SetupAllSlots(T simObject){
         if(prefabMeshObject==null||simObject.simObjectSlots.Count>0)return;
         CopyLocalTransform(
          prefabMeshObject.transform,
          simObject.simObjectSlotsRoot
         );
         for(int i=0;i<slotPrefabs.Length;i++){
          var slotPrefab=slotPrefabs[i];
          var slot=GameObject.Instantiate(slotPrefab);
          slot.transform.SetParent(simObject.simObjectSlotsRoot,false);
          CopyLocalTransform(slotPrefab.transform,slot.transform);
          simObject.simObjectSlots.Add(slot);
         }
        }
        private static void CopyLocalTransform(Transform source,Transform target){
         target.localPosition=source.localPosition;
         target.localRotation=source.localRotation;
         target.localScale   =source.localScale;
        }
        internal override void Despawn(SimObject simObject){
         DespawnSimObject((T)simObject);
        }
        protected virtual void DespawnSimObject(T simObject){
         var manager=SimObjectManager.singleton;
         manager.OnDespawning(simObject);
         simObject.OnDespawning();
         ReturnId(simObject);
         manager.instancedRendering.RemoveInstance((simObject.simObjectType,simObject.variant),simObject.instancedRenderingIndex);
         simObject.instancedRenderingIndex=-1;
         factoryPool.Return(simObject);
        }
    }
}