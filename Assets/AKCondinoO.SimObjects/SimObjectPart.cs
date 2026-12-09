using AKCondinoO.SimActors.SimInteractions;
using AKCondinoO.SimObjects.StateMachines;
using System;
using UnityEngine;
namespace AKCondinoO.SimObjects{
    internal partial class SimObjectPart:MonoBehaviour,IInteractable{
     [SerializeField]internal int[]usePartMeshSubMeshesForCollider;
     [SerializeField]internal GameObject simObjectPartRendererComponents;
     [SerializeField]internal GameObject simObjectPartCollisionComponents;
     internal MeshRenderer simObjectPartMeshRenderer;
     internal MeshFilter   simObjectPartMeshFilter;
     internal SimObjectCollisionVolume simObjectPartCollisionVolume;
     protected SimObjectPartStateMachine partStateMachine;
     public StateMachine stateMachine=>partStateMachine;
     internal SimObject holder;
        public virtual StateMachine BuildStateMachine(IInteractable interactable,StateDefinition[]stateDefinitions){
         return partStateMachine=new SimObjectPartStateMachine(interactable,stateDefinitions);
        }
        internal virtual void ManualUpdate(){
        }
    }
}