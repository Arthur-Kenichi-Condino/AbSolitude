using AKCondinoO.Bootstrap;
using AKCondinoO.SimActors.SimInteractions;
using AKCondinoO.SimObjects.StateMachines;
using UnityEngine;
namespace AKCondinoO.SimObjects{
    internal partial class Book:SimObject,IInteractable{
     protected BookStateMachine bookStateMachine;
     public StateMachine stateMachine=>bookStateMachine;
        public virtual StateMachine BuildStateMachine(IInteractable interactable,StateDefinition[]stateDefinitions){
         Logs.Debug(()=>"'Book.BuildStateMachine called':stateDefinitions.Length:"+stateDefinitions.Length);
         return bookStateMachine=new BookStateMachine(interactable,stateDefinitions);
        }
    }
}