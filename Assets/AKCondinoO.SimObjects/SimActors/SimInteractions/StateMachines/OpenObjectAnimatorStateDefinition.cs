using AKCondinoO.Bootstrap;
using AKCondinoO.SimActors.SimInteractions;
using System;
using UnityEngine;
using static AKCondinoO.SimObjects.SimObjectAnimatorMotionEventDefinition;
namespace AKCondinoO.SimObjects.StateMachines{
    internal struct AnimatorTransitionContext{
     internal IInteractable interactable;
     internal string closedMotion;
     internal string openMotion;
     public SimObjectAnimatorController controller;
    }
    internal class OpenObjectAnimatorStateDefinition:StateDefinition,IStateEvaluator{
     [SerializeField]internal string closedMotion;
     [SerializeField]internal string openMotion;
     internal override(Type type,string definitionId)poolId=>(typeof(OpenObjectAnimatorState),$"{GetInstanceID()}_{closedMotion}_{openMotion}");
        internal override void RegisterState(){
         Logs.Debug(()=>"register:"+poolId+";closedMotion:"+closedMotion+";openMotion:"+openMotion);
         IState    .Register(poolId,()=>new OpenObjectAnimatorState(this));
         IStateTask.Register(poolId,()=>new OpenObjectAnimatorTask (this));
        }
        internal override State SetupState(IInteractable interactable){
         var state=(OpenObjectAnimatorState)IState.Rent(poolId);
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
        public virtual bool IsTheStateOf(IInteractable interactable){
         if(interactable is SimObject simObject&&simObject.simObjectAnimatorController!=null){
          var controller=simObject.simObjectAnimatorController;
          return IsOpen(controller,this);
         }
         return false;
        }
        internal static bool IsOpen(SimObjectAnimatorController controller,OpenObjectAnimatorStateDefinition def){
         bool isOpen=controller.IsMotionCompleted(def.openMotion);
         Logs.Debug(()=>"'IsOpen?':"+isOpen);
         return isOpen;
        }
    }
    internal class OpenObjectAnimatorState:State,IState<AnimatorTransitionContext>{
        internal OpenObjectAnimatorState(OpenObjectAnimatorStateDefinition definition):base(definition){
        }
     protected AnimatorTransitionContext context;
        public override void OnReturnToPoolRecycle(){
         context=default;
        }
        public virtual void Setup(in AnimatorTransitionContext context){
         this.context=context;
        }
        public override void Enter(){
         if(context.controller!=null){
          var task=(OpenObjectAnimatorTask)IStateTask.Rent(definition.poolId);
          task.Setup(in context);
          tasks.Add(task);
         }
        }
    }
    internal class OpenObjectAnimatorTask:StateTask,IStateTask<AnimatorTransitionContext>{
        internal OpenObjectAnimatorTask(OpenObjectAnimatorStateDefinition definition):base(definition){
        }
     protected AnimatorTransitionContext context;
     protected string closedMotion;
     protected string openMotion;
     protected SimObjectAnimatorController controller;
        public override void OnReturnToPoolRecycle(){
         context=default;
         closedMotion=null;
         openMotion=null;
         controller=null;
         started=false;
         openCollidersConfigured=false;
        }
        public virtual void Setup(in AnimatorTransitionContext context){
         this.context=context;
         closedMotion=context.closedMotion;
         openMotion=context.openMotion;
         controller=context.controller;
         Logs.Debug(()=>"controller:"+controller+";closedMotion:"+closedMotion+";openMotion:"+openMotion);
        }
     protected bool started=false;
     protected bool openCollidersConfigured;
        public override void Tick(float dt){
         if(!started){
          controller.TryPlayMotion(openMotion);
          started=true;
         }
         if(
          !openCollidersConfigured&&
          controller.TryProcessAnimationEvent(
           openMotion,
           SimObjectAnimatorEventId.OpenEnd
          )
         ){
          Logs.Debug(()=>"openCollidersConfigured");
          openCollidersConfigured=true;
         }
        }
        public override bool IsComplete=>
         OpenObjectAnimatorStateDefinition.IsOpen(context.controller,(OpenObjectAnimatorStateDefinition)definition)&&
         openCollidersConfigured;
    }
}