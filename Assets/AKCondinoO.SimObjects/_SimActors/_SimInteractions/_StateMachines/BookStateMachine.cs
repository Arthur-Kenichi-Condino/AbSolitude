using AKCondinoO.SimActors.SimInteractions;
using AKCondinoO.SimObjects.StateMachines;
using UnityEngine;
namespace AKCondinoO.SimObjects.StateMachines{
    internal class BookStateMachine:StateMachine{
        internal BookStateMachine(IInteractable interactable,StateDefinition[]stateDefinitions):base(interactable,stateDefinitions){
        }
    }
}