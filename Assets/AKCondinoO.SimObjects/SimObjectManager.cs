using AKCondinoO.Bootstrap;
using AKCondinoO.PersistentData;
using AKCondinoO.SimActors;
using AKCondinoO.SimObjects.StateMachines;
using AKCondinoO.Sims;
using AKCondinoO.Utilities;
using AKCondinoO.World;
using AKCondinoO.World.Spawning;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Rendering;
using static AKCondinoO.SimActors.SimDirector;
namespace AKCondinoO.SimObjects{
    internal class SimObjectManager:MonoSingleton<SimObjectManager>{
     [SerializeField]private SimObjectPrefabs[]prefabsRegistry;
     [SerializeField]internal LayersConfiguration layersConfiguration;
     internal SimObjectPhysics physicsManager;
     [SerializeField]private bool       debugSpawnTest=false;
     [SerializeField]private SimObject  debugSpawnType=null;
     [SerializeField]private int        debugSpawnCount=1;
     [SerializeField]private Vector3    debugSpawnPosition;
     [SerializeField]private Quaternion debugSpawnRotation=Quaternion.identity;
     [SerializeField]private Vector3    debugSpawnScale=Vector3.one;
     [SerializeField]internal int debugSpawnCoordsDrawHeight=30; 
        protected override void Awake(){
         base.Awake();
         physicsManager=new(this);
         if(singleton==this){
         }
        }
        protected override void OnDestroy(){
         Camera.onPreCull-=RenderInstanced;
         if(singleton==this){
         }
         base.OnDestroy();
        }
     internal SimObjectInstancedRendering instancedRendering;
     internal SimObjectSaveSystem simObjectSaveSystem;
     internal BiomesSimObjectSpawningSystem biomesSpawningSystem;
     internal SimIds simIds;
     internal readonly Dictionary<(Type type,string variant),SimObjectFactoryBase>simObjectFactories=new();
     private Coroutine spawnCoroutine;
     private Coroutine simStaticObjectManualUpdateInLotsCoroutine;
     private int initialized;
     internal bool isInitialized=>Volatile.Read(ref initialized)!=0;
     internal readonly ManualResetEventSlim initializationCompleted=new(false);
        public override void Initialize(){
         base.Initialize();
         instancedRendering=new();
         simObjectSaveSystem=new();
         biomesSpawningSystem=new();
         simIds=new();
         if(this!=null){
          foreach(var prefabsRegistered in prefabsRegistry){
           foreach(var prefab in prefabsRegistered.list){
            var type=prefab.simObject.simObjectType;
            var variant=prefab.simObject.variant;
            var key=(type,variant);
            simObjectFactories[key]=
             prefab.simObject.IsSimActor()
              ?new SimActorFactory<SimActor>((SimActor)prefab.simObject,transform)
              :new SimObjectFactory<SimObject>(prefab.simObject,transform);
            if(prefab.simObject.IsSimObjectStatic()){
             simStaticObjects.Add(key,new());
             lazyUpdaterSnapshot.Add(key,new());
            }else if(prefab.simObject.IsSimActor()){
             sims.Add(key,new());
             SimDirector.singleton.OnSimActorFactoryCreated(key,prefab);
            }else{
             simObjects.Add(key,new());
            }
           }
          }
          spawnCoroutine=StartCoroutine(SpawnCoroutine());
          simStaticObjectManualUpdateInLotsCoroutine=StartCoroutine(SimStaticObjectManualUpdateInLotsCoroutine());
         }
         Camera.onPreCull+=RenderInstanced;
         Volatile.Write(ref initialized,1);
         initializationCompleted.Set();
        }
        internal void WaitUntilInitialized(){
         initializationCompleted.Wait();
        }
        internal SimObject GetPrefab(Type type,string variant){
         WaitUntilInitialized();
         var key=(type,variant);
         if(simObjectFactories.TryGetValue(key,out var factory)){
          return factory.pool.prefab;
         }
         return null;
        }
        public override void PreShutdown(){
         if(this!=null){
          if(spawnCoroutine!=null){
           StopCoroutine(spawnCoroutine);
          }
          if(simStaticObjectManualUpdateInLotsCoroutine!=null){
           StopCoroutine(simStaticObjectManualUpdateInLotsCoroutine);
          }
         }
         base.PreShutdown();
        }
        public override void Shutdown(){
         foreach(var kvp1 in simObjects){
          var simObjectsById=kvp1.Value;
          foreach(var kvp2 in simObjectsById){
           var simObject=kvp2.Value;
           simObject.OnShutdown();
          }
         }
         foreach(var kvp1 in simStaticObjects){
          var simObjectsById=kvp1.Value;
          foreach(var kvp2 in simObjectsById){
           var simObject=kvp2.Value;
           simObject.OnShutdown();
          }
         }
         foreach(var kvp1 in sims){
          var simObjectsById=kvp1.Value;
          foreach(var kvp2 in simObjectsById){
           var simObject=kvp2.Value;
           simObject.OnShutdown();
          }
         }
         Camera.onPreCull-=RenderInstanced;
         physicsManager.OnShutdown();
         foreach(var kvp in simObjectFactories){
          var factory=kvp.Value;
          factory.Destroy();
         }
         simObjectFactories.Clear();
         if(spawnQueue.Count>0){
          while(spawnQueue.Count>0){
           SpawnList.pool.Return(spawnQueue.Dequeue());
          }
         }
         instancedRendering.Clear(true);
         base.Shutdown();
        }
     internal readonly Queue<SpawnList>spawnQueue=new();
        IEnumerator SpawnCoroutine(){
         const double maxTimePerFrame=0.001d;//  ...unidade: em segundos
         while(true){
          yield return null;
          if(spawnQueue.Count>0){
           double startTime=Time.realtimeSinceStartupAsDouble;
           while(spawnQueue.Count>0){
            SpawnList spawnList=spawnQueue.Dequeue();
            while(spawnList.SpawnNext(simObjectFactories)){
             if(ShouldYield())yield return null;
            }
            SpawnList.pool.Return(spawnList);
            if(ShouldYield())yield return null;
           }
           bool ShouldYield(){
            if(Time.realtimeSinceStartupAsDouble-startTime>=maxTimePerFrame){
             startTime=Time.realtimeSinceStartupAsDouble;
             return true;
            }
            return false;
           }
          }
         }
        }
        internal bool Exists(Type type,string variant,ulong id,out SimObject simObject){
         var key=(type,variant);
         if(SimObject.IsSimObjectStatic(type)){
          if(simStaticObjects.TryGetValue(key,out var simStaticObjectsById)){
           bool exists=simStaticObjectsById.TryGetValue(id,out var simStaticObject);
           if(exists){
            simObject=simStaticObject;
            return true;
           }
          }
         }else if(SimObject.IsSimActor(type)){
          if(sims.TryGetValue(key,out var simsById)){
           bool exists=simsById.TryGetValue(id,out var sim);
           if(exists){
            simObject=sim;
            return true;
           }
          }
         }else{
          if(simObjects.TryGetValue(key,out var simObjectsById)){
           return simObjectsById.TryGetValue(id,out simObject);
          }
         }
         simObject=null;
         return false;
        }
     internal readonly Dictionary<(Type type,string variant),Dictionary<ulong,SimObject>>simObjects=new();
     internal readonly Dictionary<(Type type,string variant),Dictionary<ulong,SimObjectStatic>>simStaticObjects=new();
     internal readonly Dictionary<(Type type,string variant),Dictionary<ulong,SimActor>>sims=new();
        internal void OnSpawn(SimObject simObject){
         var key=(simObject.simObjectType,simObject.variant);
         if(simObject.IsSimObjectStatic()){
          simStaticObjects[key][simObject.id]=(SimObjectStatic)simObject;
          WorldSimObjectSpatialMap.singleton.RegisterSimObject(simObject);
         }else if(simObject.IsSimActor()){
          var simActor=(SimActor)simObject;
          sims[key][simObject.id]=simActor;
          SimDirector.singleton.OnSimSpawn(simActor);
         }else{
          simObjects[key][simObject.id]=simObject;
          WorldSimObjectSpatialMap.singleton.RegisterSimObject(simObject);
         }
        }
        internal void Despawn(SimObject simObject){
         if(simObjectFactories.TryGetValue((simObject.simObjectType,simObject.variant),out var factory)){
          factory.Despawn(simObject);
         }
        }
        internal void OnDespawning(SimObject simObject){
         var key=(simObject.simObjectType,simObject.variant);
         if(simObject.IsSimObjectStatic()){
          simStaticObjects[key].Remove(simObject.id);
          WorldSimObjectSpatialMap.singleton.UnregisterSimObject(simObject);
         }else if(simObject.IsSimActor()){
          var simActor=(SimActor)simObject;
          sims[key].Remove(simObject.id);
          SimDirector.singleton.OnSimDespawning(simActor);
         }else{
          simObjects[key].Remove(simObject.id);
          WorldSimObjectSpatialMap.singleton.UnregisterSimObject(simObject);
         }
        }
     internal readonly HashSet<StateMachines.StateMachine>stateMachinesRunning=new();
        public override void ManualUpdate(){
         base.ManualUpdate();
         foreach(var stateMachine in stateMachinesRunning){
          stateMachine.Tick(Time.deltaTime);
         }
         foreach(var kvp1 in sims){
          var simsById=kvp1.Value;
          foreach(var kvp2 in simsById){
           var sim=kvp2.Value;
           sim.DynamicUpdate();
          }
         }
         foreach(var kvp1 in simObjects){
          var simObjectsById=kvp1.Value;
          foreach(var kvp2 in simObjectsById){
           var simObject=kvp2.Value;
           simObject.DynamicUpdate();
          }
         }
         physicsManager.OnManualUpdate();
         simObjectSaveSystem.OnManualUpdate();
         FlushSpawnRequests();
        }
        internal void OnStateMachinesRunning(StateMachines.StateMachine stateMachine){
         stateMachinesRunning.Add(stateMachine);
        }
     internal readonly Dictionary<(Type type,string variant),List<SimObject>>lazyUpdaterSnapshot=new();
        IEnumerator SimStaticObjectManualUpdateInLotsCoroutine(){
         const double maxTimePerFrame=0.001d;//  ...unidade: em segundos
         while(true){
          double startTime=Time.realtimeSinceStartupAsDouble;
          foreach(var kvp in lazyUpdaterSnapshot){
           var key=kvp.Key;
           var simStaticObjectsList=kvp.Value;
           simStaticObjectsList.AddRange(this.simStaticObjects[key].Values);
           if(ShouldYield())yield return null;
           foreach(var simStaticObject in simStaticObjectsList){
            simStaticObject.LazyUpdate();
            if(ShouldYield())yield return null;
           }
           simStaticObjectsList.Clear();
          }
          yield return null;
          bool ShouldYield(){
           if(Time.realtimeSinceStartupAsDouble-startTime>=maxTimePerFrame){
            startTime=Time.realtimeSinceStartupAsDouble;
            return true;
           }
           return false;
          }
         }
        }
        void RenderInstanced(Camera camera){
         if(camera.cameraType!=CameraType.Game&&camera.cameraType!=CameraType.SceneView){return;}
          #if UNITY_EDITOR
           if(camera.cameraType==CameraType.SceneView&&(UnityEditor.SceneView.lastActiveSceneView==null||camera!=UnityEditor.SceneView.lastActiveSceneView.camera)){
            return;
           }
          #endif
         if(instancedRendering!=null)instancedRendering.DrawAll();
        }
        internal void OnChunkRefAdded(Vector2Int cCoord){
        }
        internal void OnEnsureChunkExists(Vector2Int cCoord){
        }
        internal void OnChunkExists(WorldChunk chunk){
         simObjectSaveSystem.OnChunkExists(chunk);
        }
     internal readonly List<SpawnRequest>spawnRequests=new();
        internal void FlushSpawnRequests(){
         #region Debug
             if(debugSpawnTest&&debugSpawnType!=null){
              debugSpawnTest=false;
              SpawnRequest spawnRequest=new(){
               type    =debugSpawnType.simObjectType,
               variant =debugSpawnType.variant,
               count   =debugSpawnCount,
               position=debugSpawnPosition,
               rotation=debugSpawnRotation,
               scale   =debugSpawnScale,
              };
              spawnRequests.Add(spawnRequest);
             }
         #endregion
         if(spawnRequests.Count>0){
          SpawnJob spawnJob=SpawnJob.Rent(typeof(SpawnJob));
          bool scheduled=ThreadDispatcher.TrySchedule(spawnJob);
          Logs.Debug(()=>"scheduled:"+scheduled);
          if(!scheduled){
           SpawnJob.Return(spawnJob.GetType(),spawnJob);
          }else{
           spawnRequests.Clear();
          }
         }
        }
        internal struct SpawnRequest{
         internal Type type;
         internal string variant;
         internal int count;
         internal Vector3 position;
         internal Quaternion rotation;
         internal Vector3 scale;
        }
        internal class SpawnJob:MultithreadedContainerJob{
         static readonly Dictionary<(Type,string),ObjectPoolBase>spawnJobPool=new(){
          {(typeof(SpawnJob           ),""),Pool.GetPool<SpawnJob           >("",()=>new(),(SpawnJob            item)=>{item.OnReturnToPoolRecycle();})},
          {(typeof(SimSpawnJob        ),""),Pool.GetPool<SimSpawnJob        >("",()=>new(),(SimSpawnJob         item)=>{item.OnReturnToPoolRecycle();})},
          {(typeof(CriticalSimSpawnJob),""),Pool.GetPool<CriticalSimSpawnJob>("",()=>new(),(CriticalSimSpawnJob item)=>{item.OnReturnToPoolRecycle();})},
         };
        internal static SpawnJob Rent(Type poolId){
         return(SpawnJob)spawnJobPool[(poolId,"")].ObjectRent();
        }
        internal static void Return(Type poolId,SpawnJob spawnJob){
         spawnJobPool[(poolId,"")].ObjectReturn(spawnJob);
        }
         protected readonly List<SpawnRequest>requested=new();
            protected virtual void OnReturnToPoolRecycle(){
             requested.Clear();
            }
         protected SpawnList spawnList;
            public void CancelGraciously(){
            }
            public void OnDoScheduleSetContainerData(){
             PrepareSpawnJob();
            }
            protected virtual void PrepareSpawnJob(){
             var singleton=SimObjectManager.singleton;
             requested.AddRange(singleton.spawnRequests);
            }
            public void ExecuteAtBackgroundThread(){
             Logs.Debug(()=>"SpawnJob.ExecuteAtBackgroundThread");
             spawnList=SpawnList.pool.Rent();
             FillSpawnList();
            }
            protected virtual void FillSpawnList(){
             foreach(var request in requested){
              for(int i=0;i<request.count;i++){
               spawnList.Add(
                new(request.type,request.variant,0,request.position,request.rotation,request.scale)
               );
              }
             }
            }
            public void OnCompletedDoAtMainThread(){
             EnqueueSpawnList();
             Return(GetType(),this);
            }
            protected virtual void EnqueueSpawnList(){
             var singleton=SimObjectManager.singleton;
             if(!object.ReferenceEquals(singleton,null)){
              singleton.spawnQueue.Enqueue(spawnList);
             }else{
              SpawnList.pool.Return(spawnList);
             }
             spawnList=null;
            }
        }
        void OnDrawGizmosSelected(){
        }
    }
    internal class SpawnList{
     internal static readonly Utilities.ObjectPool<SpawnList>pool=
      Pool.GetPool<SpawnList>(
       "",
       ()=>new(),
       (SpawnList item)=>{item.Clear();}
      );
     internal bool dequeued{get;private set;}
     private readonly List<SimObjectSpawn>data;
     private readonly Dictionary<int,SimObjectPersistentData>readData;
     private int currentIndex;
        internal SpawnList():this(0){
        }
        internal SpawnList(int capacity){
         data=new(capacity);
         readData=new(capacity);
         currentIndex=0;
         dequeued=true;
        }
        internal void Add(SimObjectSpawn toSpawn,SimObjectPersistentData persistentData=null){
         data.Add(toSpawn);
         if(persistentData!=null){
          readData.Add(data.Count-1,persistentData);
         }
         dequeued=false;
        }
        internal void Clear(){
         data.Clear();
         if(readData.Count>0){
          foreach(var kvp in readData){
           SimObjectPersistentData.Return(kvp.Value.GetType(),kvp.Value);
          }
          readData.Clear();
         }
         currentIndex=0;
         dequeued=true;
        }
        internal bool SpawnNext(Dictionary<(Type type,string variant),SimObjectFactoryBase>simObjectPrefabs){
         if(currentIndex>=data.Count){
          dequeued=true;
          return false;
         }
         int index=currentIndex++;
         SimObjectSpawn item=data[index];
         readData.TryGetValue(index,out var persistentData);
         if(simObjectPrefabs.TryGetValue((item.simObjectType,item.variant),out var factory)){
          readData.Remove(index);
          var simObject=factory.Spawn(item,persistentData);
         }
         return true;
        }
    }
    internal struct SimObjectSpawn{
     internal Type simObjectType;
     internal string variant;
     internal ulong id;
     internal Vector3 position;
     internal Quaternion rotation;
     internal Vector3 scale;
        internal SimObjectSpawn(Type simObjectType,string variant,ulong id=0,Vector3 position=default,Quaternion rotation=default,Vector3 scale=default){
         this.simObjectType=simObjectType;
         this.variant=variant;
         this.id=id;
         this.position=position;
         this.rotation=rotation;
         this.scale=scale;
        }
    }
}