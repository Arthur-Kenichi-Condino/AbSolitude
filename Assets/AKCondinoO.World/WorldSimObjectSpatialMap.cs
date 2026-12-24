using AKCondinoO.Bootstrap;
using AKCondinoO.PersistentData;
using AKCondinoO.SimObjects;
using AKCondinoO.Utilities;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using UnityEngine;
using static AKCondinoO.PhysicsUtil;
using static AKCondinoO.World.SimObjects.ChunkSimObjectSpawner.BiomesSimObjectSpawnerJob;
using static AKCondinoO.World.WorldChunkManagerConst;
namespace AKCondinoO.World{
    internal class WorldSimObjectSpatialMap:MonoSingleton<WorldSimObjectSpatialMap>{
     private static readonly ReaderWriterLockSlim rwl=new(LockRecursionPolicy.SupportsRecursion);
     internal readonly Dictionary<int,HashSet<OrientedBounds>>registering=new();
     private static readonly ConcurrentDictionary<Vector2Int,SpawnSpatialMap>spawnSpatialMapsBycCoord=new();
        internal static void RegisterSimObjectSpawn(int layer,Vector2Int cCoord,SpawnReserve spawn){
         //Logs.Debug(()=>"spawn:"+spawn.pos);
         var ownercCoord=cCoord;
         var entry=SpawnSpatialEntry.pool.Rent();
         entry.layer=layer;
         entry.obb=spawn.obb;
         entry.ownercCoord=ownercCoord;
         Bounds worldBounds=spawn.obb.ToAABB();
         Vector2Int minChunk=vecPosTocCoord(worldBounds.min);
         Vector2Int maxChunk=vecPosTocCoord(worldBounds.max);
         Vector2Int minOffset=minChunk-cCoord;
         Vector2Int maxOffset=maxChunk-cCoord;
         for(int x=minOffset.x;x<=maxOffset.x;x++){
         for(int z=minOffset.y;z<=maxOffset.y;z++){
          Vector2Int cCoord2=cCoord+new Vector2Int(x,z);
          entry.occupiedcCoords.Add(cCoord2);
          GetOrAddSpawnSpatialMap(cCoord2);
         }}
         bool registered=false;
         rwl.EnterWriteLock();
         try{
          var ownerMap=GetOrAddSpawnSpatialMap(ownercCoord);
          if(!(registered=ownerMap.TryRegister(layer,spawn,entry))){
           goto _End;
          }
          ownerMap.Add(layer,spawn,entry);
          for(int x=minOffset.x;x<=maxOffset.x;x++){
          for(int z=minOffset.y;z<=maxOffset.y;z++){
           Vector2Int cCoord2=cCoord+new Vector2Int(x,z);
           if(cCoord2==ownercCoord){
            continue;
           }
           var map=GetOrAddSpawnSpatialMap(cCoord2);
           if(map.TryRegister(layer,spawn,entry)){
            map.Add(layer,spawn,entry);
           }
          }}
         }catch(Exception e){
          Logs.Error(e?.Message+"\n"+e?.StackTrace+"\n"+e?.Source);
          Logs.Warning("spawn.obb:"+spawn.obb);
         }finally{
          rwl.ExitWriteLock();
         }
         _End:{}
         if(!registered){
          SpawnSpatialEntry.pool.Return(entry);
         }
        }
     internal static readonly Utilities.ObjectPool<HashSet<SpawnSpatialEntry>>visitedPool=
      Pool.GetPool<HashSet<SpawnSpatialEntry>>(
       "",()=>new(),(HashSet<SpawnSpatialEntry>item)=>{item.Clear();}
      );
        internal static bool HasSpawnConflicts(int layer,Vector2Int cCoord,SpawnCandidate candidate){
         Bounds worldBounds=candidate.obb.ToAABB();
         Vector2Int minChunk=vecPosTocCoord(worldBounds.min);
         Vector2Int maxChunk=vecPosTocCoord(worldBounds.max);
         Vector2Int minOffset=minChunk-cCoord;
         Vector2Int maxOffset=maxChunk-cCoord;
         HashSet<SpawnSpatialEntry>visited=visitedPool.Rent();
         rwl.EnterReadLock();
         try{
          for(int x=minOffset.x;x<=maxOffset.x;x++){
          for(int z=minOffset.y;z<=maxOffset.y;z++){
           Vector2Int cCoord2=cCoord+new Vector2Int(x,z);
           if(!spawnSpatialMapsBycCoord.TryGetValue(cCoord2,out var map)){
            continue;
           }
           foreach(var kvp in map.occupantsByLayer){
            int otherLayer=kvp.Key;
            if(otherLayer>=layer)continue;
            foreach(var entry in kvp.Value.Values){
             if(!visited.Add(entry))continue;
             if(candidate.obb.Intersects(entry.obb)){
              return true;
             }
            }
           }
          }}
         }catch(Exception e){
          Logs.Error(e?.Message+"\n"+e?.StackTrace+"\n"+e?.Source);
         }finally{
          rwl.ExitReadLock();
          visitedPool.Return(visited);
         }
         return false;
        }
        private static SpawnSpatialMap GetOrAddSpawnSpatialMap(Vector2Int cCoord){
         SpawnSpatialMap newMap=null;
         var map=spawnSpatialMapsBycCoord.GetOrAdd(
          cCoord,
          _=>{
           newMap=SpawnSpatialMap.pool.Rent();
           newMap.cCoord=cCoord;
           return newMap;
          }
         );
         if(newMap!=null&&!ReferenceEquals(map,newMap)){
          SpawnSpatialMap.pool.Return(newMap);
         }
         return map;
        }
     private readonly Dictionary<SimObject,SimObjectSpatialEntry>simObjectEntries=new();
     private readonly Dictionary<Vector2Int,SimObjectSpatialMap>simObjectSpatialMapsBycCoord=new();
        internal void RegisterPotentialSimObject(SimObject simObject){
         if(simObject==null)return;
         if(!simObjectEntries.TryGetValue(simObject,out var entry)){
          entry=SimObjectSpatialEntry.pool.Rent();
          entry.simObject=simObject;
          simObjectEntries.Add(simObject,entry);
         }
         //  Preserva a posição FIFO se já estiver aguardando.
         EnqueuePlacement(entry);
         RemoveSimObjectFromMaps(entry);
         RegisterSimObjectInMaps(entry,false);
        }
        internal void RegisterSimObject(SimObject simObject){
         if(simObject==null)return;
         if(!simObjectEntries.TryGetValue(simObject,out var entry)){
          return;
         }
         DequeuePlacement(entry);
         RemoveSimObjectFromMaps(entry);
         RegisterSimObjectInMaps(entry,true);
        }
        internal void UnregisterSimObject(SimObject simObject){
         if(simObject==null)return;
         if(!simObjectEntries.Remove(simObject,out var entry)){
          return;
         }
         DequeuePlacement(entry);
         RemoveSimObjectFromMaps(entry);
         SimObjectSpatialEntry.pool.Return(entry);
        }
        private void RegisterSimObjectInMaps(
         SimObjectSpatialEntry entry,
         bool isRegistered
        ){
         var worldBounds=entry.worldBounds=entry.simObject.worldBounds;
         Vector2Int minChunk=vecPosTocCoord(worldBounds.min);
         Vector2Int maxChunk=vecPosTocCoord(worldBounds.max);
         Vector2Int simObjectcCoord=vecPosTocCoord(worldBounds.center);
         entry.simObjectcCoord=simObjectcCoord;
         entry.isRegistered=isRegistered;
         for(int x=minChunk.x;x<=maxChunk.x;x++){
         for(int z=minChunk.y;z<=maxChunk.y;z++){
          Vector2Int cCoord=new(x,z);
          entry.occupiedcCoords.Add(cCoord);
          var map=GetOrAddSimObjectSpatialMap(cCoord);
          if(isRegistered){
           map.registered.Add(entry);
          }else{
           map.potential.Add(entry);
          }
         }}
        }
        private void RemoveSimObjectFromMaps(SimObjectSpatialEntry entry){
         foreach(var cCoord in entry.occupiedcCoords){
          if(!simObjectSpatialMapsBycCoord.TryGetValue(cCoord,out var map)){
           continue;
          }
          map.potential.Remove(entry);
          map.registered.Remove(entry);
         }
         entry.occupiedcCoords.Clear();
        }
        private SimObjectSpatialMap GetOrAddSimObjectSpatialMap(Vector2Int cCoord){
         if(!simObjectSpatialMapsBycCoord.TryGetValue(cCoord,out var map)){
          simObjectSpatialMapsBycCoord.Add(cCoord,
           map=SimObjectSpatialMap.pool.Rent()
          );
         }
         return map;
        }
     internal readonly LinkedList<SimObjectSpatialEntry>placementQueue=new();
        void EnqueuePlacement(SimObjectSpatialEntry entry){
         if(entry.placementNode!=null)return;
         entry.placementNode=placementQueue.AddLast(entry);
        }
        void DequeuePlacement(SimObjectSpatialEntry entry){
         var node=entry.placementNode;
         if(node==null)return;
         placementQueue.Remove(node);
         entry.placementNode=null;
        }
        internal bool IsNextPlacement(SimObjectSpatialEntry entry){
         return placementQueue.First!=null&&
                ReferenceEquals(placementQueue.First.Value,entry);
        }
        internal bool IsRegistered(SimObject simObject){
         return simObject!=null&&
                simObjectEntries.TryGetValue(simObject,out var entry)&&
                entry.isRegistered;
        }
        internal bool TryResolvePlacement(SimObject simObject,bool hasOverlaps,HashSet<Collider>anyOverlaps,bool bufferSaturated){
         //  1. Só processa quando este objeto for o primeiro da fila.
         if(!simObjectEntries.TryGetValue(simObject,out var entry)||entry==null||
            !IsNextPlacement(entry)){
          return false;
         }
         bool blocked=bufferSaturated;
         //  2. Sem overlap confirmado, pode ser registrado.
         if(!blocked&&hasOverlaps){
          foreach(var collider in anyOverlaps){
           if(collider==null)continue;
           //  Identificar o SimObject proprietário do collider.
           var reference=collider.GetComponent<SimObjectReferenceComponent>();
           SimObject otherSimObject=null;
           if(reference!=null){
            otherSimObject=reference.simObject;
            if(otherSimObject==null&&reference.simObjectPart!=null){
             otherSimObject=reference.simObjectPart.holder;
            }
           }
           //  Collider do próprio objeto não pode bloqueá-lo.
           if(otherSimObject==simObject)continue;
           //  Objetos ainda não registrados não venceram a disputa FIFO.
           // Ambiente, objeto sem referência ou SimObject registrado bloqueia.
           if(otherSimObject==null||IsRegistered(otherSimObject)){
            blocked=true;
            break;
           }
          }
         }
         if(blocked){
          UnregisterSimObject(simObject);
          //  Descartar/desativar o objeto.
          simObject.simObjectCollisionController.OnOverlapping();
          return true;
         }
         //  3. Conquistou a posição segura.
         RegisterSimObject(simObject);
         simObject.simObjectCollisionController.OnValidTransform();
         return true;
        }
        internal void CollectOverlappingEntries(
         Bounds bounds,
         Collider[]ignoredColliders,
         int ignoredLayersMask,
         HashSet<SimObjectSpatialEntry>results
        ){
         results.Clear();
         Vector2Int minChunk=vecPosTocCoord(bounds.min);
         Vector2Int maxChunk=vecPosTocCoord(bounds.max);
         for(int x=minChunk.x;x<=maxChunk.x;++x){
         for(int z=minChunk.y;z<=maxChunk.y;++z){
          if(!simObjectSpatialMapsBycCoord.TryGetValue(
           new Vector2Int(x,z),out var map
          )){
           continue;
          }
          foreach(var entry in map.potential){
           AddOverlappingEntry(
            entry,bounds,ignoredColliders,ignoredLayersMask,results
           );
          }
          foreach(var entry in map.registered){
           AddOverlappingEntry(
            entry,bounds,ignoredColliders,ignoredLayersMask,results
           );
          }
         }}
        }
        static void AddOverlappingEntry(
         SimObjectSpatialEntry entry,
         Bounds bounds,
         Collider[]ignoredColliders,
         int ignoredLayersMask,
         HashSet<SimObjectSpatialEntry>results
        ){
         if(results.Contains(entry))return;
         if(entry.simObject==null)return;
         if(!entry.worldBounds.Intersects(bounds))return;
         var collisionController=entry.simObject.simObjectCollisionController;
         if(collisionController==null||collisionController.volumes.Length==0)
          return;
         var colliders=collisionController.volumes[0].collider;
         if(colliders==null)return;
         for(int i=0;i<colliders.Length;++i){
          var candidate=colliders[i];
          if(candidate==null)continue;
          if((ignoredLayersMask&(1<<candidate.gameObject.layer))!=0)
           continue;
          bool ignored=false;
          if(ignoredColliders!=null){
           for(int j=0;j<ignoredColliders.Length;++j){
            if(candidate==ignoredColliders[j]){
             ignored=true;
             break;
            }
           }
          }
          if(ignored)continue;
          results.Add(entry);
          return;
         }
        }
    }
    internal class SpawnSpatialMap{
     internal static readonly Utilities.ObjectPool<SpawnSpatialMap>pool=
      Pool.GetPool<SpawnSpatialMap>(
       "",
       ()=>new(),
       (SpawnSpatialMap item)=>{
        item.OnReturnToPoolRecycle();
       }
      );
     internal Vector2Int cCoord;
     internal readonly Dictionary<int,HashSet<OrientedBounds>>registered=new();
     internal readonly Dictionary<int,Dictionary<OrientedBounds,SpawnSpatialEntry>>occupantsByLayer=new();
        internal void OnReturnToPoolRecycle(){
         foreach(var kvp1 in occupantsByLayer){
          foreach(var kvp2 in kvp1.Value){
           if(kvp2.Value.ownercCoord==cCoord){
            SpawnSpatialEntry.pool.Return(kvp2.Value);
           }
          }
          kvp1.Value.Clear();
         }
         foreach(var kvp1 in registered){
          kvp1.Value.Clear();
         }
         cCoord=default;
        }
        internal bool TryRegister(int layer,SpawnReserve spawn,SpawnSpatialEntry entry){
         if(!registered.TryGetValue(layer,out var registrations)){
          registered.Add(layer,registrations=new());
         }
         bool result=registrations.Add(spawn.obb);
         return result;
        }
        internal void Add(int layer,SpawnReserve spawn,SpawnSpatialEntry entry){
         if(!occupantsByLayer.TryGetValue(layer,out var entries)){
          occupantsByLayer.Add(layer,entries=new());
         }
         entries.Add(spawn.obb,entry);
        }
    }
    internal class SpawnSpatialEntry{
     internal static readonly Utilities.ObjectPool<SpawnSpatialEntry>pool=
      Pool.GetPool<SpawnSpatialEntry>(
       "",
       ()=>new(),
       (SpawnSpatialEntry item)=>{
        item.OnReturnToPoolRecycle();
       }
      );
     internal int layer;
     internal OrientedBounds obb;
     internal Vector2Int ownercCoord;
     internal readonly HashSet<Vector2Int>occupiedcCoords=new();
        internal void OnReturnToPoolRecycle(){
         occupiedcCoords.Clear();
         ownercCoord=default;
         obb=default;
         layer=default;
        }
    }
    internal class SimObjectSpatialMap{
     internal static readonly Utilities.ObjectPool<SimObjectSpatialMap>pool=
      Pool.GetPool<SimObjectSpatialMap>(
       "",
       ()=>new(),
       (SimObjectSpatialMap item)=>{
        item.OnReturnToPoolRecycle();
       }
      );
        internal void OnReturnToPoolRecycle(){
         potential.Clear();
         registered.Clear();
         cCoord=default;
        }
     internal Vector2Int cCoord;
     internal readonly HashSet<SimObjectSpatialEntry>potential=new();
     internal readonly HashSet<SimObjectSpatialEntry>registered=new();
    }
    internal class SimObjectSpatialEntry{
     internal static readonly Utilities.ObjectPool<SimObjectSpatialEntry>pool=
      Pool.GetPool<SimObjectSpatialEntry>(
       "",
       ()=>new(),
       (SimObjectSpatialEntry item)=>{
        item.OnReturnToPoolRecycle();
       }
      );
        internal void OnReturnToPoolRecycle(){
         occupiedcCoords.Clear();
         simObject=null;
         worldBounds=default;
         simObjectcCoord=default;
         placementNode=null;
         isRegistered=false;
        }
     internal SimObject simObject;
     internal Bounds worldBounds;
     internal Vector2Int simObjectcCoord;
     internal readonly HashSet<Vector2Int>occupiedcCoords=new();
     internal LinkedListNode<SimObjectSpatialEntry>placementNode;
     internal bool isRegistered;
    }
}