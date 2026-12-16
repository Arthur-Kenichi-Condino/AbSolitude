using AKCondinoO.Bootstrap;
using AKCondinoO.SimActors.SimInteractions;
using System;
using UnityEngine;
using static AKCondinoO.SimObjects.SimObjectAnimatorMotionEventDefinition;
namespace AKCondinoO.SimObjects.StateMachines{
    internal class CloseObjectAnimatorStateDefinition:OpenObjectAnimatorStateDefinition{
     internal override(Type type,string definitionId)poolId=>(typeof(CloseObjectAnimatorStateDefinition),$"{GetInstanceID()}_{closedMotion}_{openMotion}");
        internal override void RegisterState(){
         Logs.Debug(()=>"register:"+poolId+";closedMotion:"+closedMotion+";openMotion:"+openMotion);
         IState    .Register(poolId,()=>new CloseObjectAnimatorState(this));
         IStateTask.Register(poolId,()=>new CloseObjectAnimatorTask (this));
        }
        internal override State SetupState(IInteractable interactable){
         var state=(CloseObjectAnimatorState)IState.Rent(poolId);
         var context=new AnimatorTransitionContext(){
          interactable=interactable,
          closedMotion=closedMotion,
          openMotion=openMotion,
         };
         if(interactable is SimObject simObject&&simObject.simObjectAnimatorController!=null){
          context.controller=simObject.simObjectAnimatorController;
         }
         state.Setup(in context);
         return state;
        }
        public override bool IsTheStateOf(IInteractable interactable){
         if(interactable is SimObject simObject&&simObject.simObjectAnimatorController!=null){
          var controller=simObject.simObjectAnimatorController;
          return IsClosed(controller,this);
         }
         return false;
        }
        internal static bool IsClosed(SimObjectAnimatorController controller,CloseObjectAnimatorStateDefinition def){
         bool isClosed=controller.IsMotionCompleted(def.closedMotion);
         Logs.Debug(()=>"'IsClosed?':"+isClosed);
         return isClosed;
        }
    }
    internal class CloseObjectAnimatorState:OpenObjectAnimatorState{
        internal CloseObjectAnimatorState(CloseObjectAnimatorStateDefinition definition):base(definition){
        }
        public override void Enter(){
         if(context.controller!=null){
          var task=(CloseObjectAnimatorTask)IStateTask.Rent(definition.poolId);
          task.Setup(in context);
          tasks.Add(task);
         }
        }
    }
    internal class CloseObjectAnimatorTask:OpenObjectAnimatorTask{
        internal CloseObjectAnimatorTask(CloseObjectAnimatorStateDefinition definition):base(definition){
        }
        public override void OnReturnToPoolRecycle(){
         base.OnReturnToPoolRecycle();
         closedCollidersConfigured=false;
        }
        public override void Setup(in AnimatorTransitionContext context){
         this.context=context;
         closedMotion=context.closedMotion;
         openMotion=context.openMotion;
         controller=context.controller;
         Logs.Debug(()=>"controller:"+controller+";closedMotion:"+closedMotion+";openMotion:"+openMotion);
        }
     protected bool closedCollidersConfigured;
        public override void Tick(float dt){
         if(!started){
          controller.TryPlayMotion(closedMotion);
          started=true;
         }
         if(
          !closedCollidersConfigured&&
          controller.TryProcessAnimationEvent(
           closedMotion,
           SimObjectAnimatorEventId.CloseEnd
          )
         ){
          Logs.Debug(()=>"closedCollidersConfigured");
          closedCollidersConfigured=true;
         }
        }
        public override bool IsComplete=>CloseObjectAnimatorStateDefinition.IsClosed(context.controller,(CloseObjectAnimatorStateDefinition)definition);
    }
}