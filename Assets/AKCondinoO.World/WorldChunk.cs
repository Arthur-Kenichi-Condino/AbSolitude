using AKCondinoO.Bootstrap;
using AKCondinoO.SimObjects;
using AKCondinoO.Utilities;
using System.Collections.Generic;
using UnityEngine;
using static AKCondinoO.World.NavMeshProvider;
using static AKCondinoO.World.WorldChunkManagerConst;
namespace AKCondinoO.World{
    internal class WorldChunk:PoolableMonoBehaviour{
     internal Bounds bounds;
     [SerializeField]internal WorldChunkTerrain terrain;
     [SerializeField]internal WorldChunkSpawning spawning;
     internal readonly HashSet<SimObject>simObjects=new();
     [SerializeField]internal bool debugDrawMeshWireframe=false;
     [SerializeField]internal bool debugDrawMeshWireframeWhenSelectedOnly=true;
     [SerializeField]internal bool debugDrawMeshWireframeDrawTriangles=true;
     [SerializeField]internal bool debugDrawMeshWireframeDrawNormals=true;
        void Awake(){
         bounds=new(new(),new(Width,Height,Depth));
         terrain.chunk=this;
         terrain.OnAwake();
         spawning.chunk=this;
         spawning.OnAwake();
        }
        internal void ManualDestroy(){
         Hibernate(cCoord,true);
         terrain.OnManualDestroy();
        }
     private bool firstCall;
        internal void Initialize(){
         if(!pooled)firstCall=true;
         pooled=false;
        }
     internal Vector2Int cCoord;
     internal Vector2Int cnkRgn;
        internal void OnEnsureExists(Vector2Int cCoord,bool regenerate=false){
         if(firstCall||cCoord!=this.cCoord||
          terrain.builder.cancelled||
          regenerate
         ){
          Hibernate(cCoord,true);
          firstCall=false;
          this.cCoord=cCoord;
          this.cnkRgn=cCoordTocnkRgn(this.cCoord);
          Generate();
         }else{
          OnExists();
         }
        }
        private void Generate(){
         transform.position=bounds.center=new Vector3(
          cnkRgn.x,
          Height/2f,
          cnkRgn.y
         );
         terrain.DoGeneration();
         spawning.DoGeneration();
        }
        internal void OnGeneratedTerrain(bool cancelled){
         if(!cancelled){
          OnGenerationStepDone();
         }
        }
        private void OnGenerationStepDone(){
         if(terrain.builder.cancelled){
          return;
         }
         OnExists();
        }
        private void OnExists(){
         if(!IsValid()){
          return;
         }
         WorldChunkManager.singleton.OnExists(this);
        }
        internal void OnClusteredNotifySource(NavMeshCluster cluster){
         terrain.navMeshBuildData.RegisterCluter(cluster);
        }
        internal bool IsValid(){
         if(terrain.builder.cancelled){
          return false;
         }
         if(terrain.builder.isBusy){
          return false;
         }
         return true;
        }
        internal void AddSimObject(SimObject simObject){
         simObjects.Add(simObject);
        }
     private bool pooled;
        internal void OnReturnToWorldPool(){
         terrain.OnChunkPool();
         pooled=true;
         foreach(var simObject in simObjects){
          simObject.OnChunkPooled();
         }
         Hibernate(cCoord);
        }
        private void Hibernate(Vector2Int nextcCoord,bool invalid=false){
         if(pooled){
         }
         terrain.navMeshBuildData.OnHibernation(invalid);
        }
        void OnDrawGizmos(){
         terrain.builder?.GizmosSelected(false);
        }
        void OnDrawGizmosSelected(){
         #if UNITY_EDITOR
          DrawGizmos.Bounds(bounds,Color.gray);
         #endif
         terrain.builder?.GizmosSelected(true);
        }
    }
}