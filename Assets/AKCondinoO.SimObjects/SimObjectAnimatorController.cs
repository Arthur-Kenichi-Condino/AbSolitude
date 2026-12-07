using AKCondinoO.Bootstrap;
using System.Collections.Generic;
using UnityEngine;
namespace AKCondinoO.SimObjects{
    internal class SimObjectAnimatorController:MonoBehaviour{
     [SerializeField]internal SimObjectAnimatorMotionsConfiguration motionsConfigurationScriptableObject;
     internal SimObject simObject;
     internal SimObjectAnimatorEventReceiver eventReceiver;
     Dictionary<int,SimObjectAnimatorMotion>motionsById;
     Dictionary<int,SimObjectAnimatorMotion>statesByHash;
        internal class SimObjectAnimatorMotion{
         internal SimObjectAnimatorMotionDefinition definition;
         internal int motionId;
         internal int layerIndex;
         internal int stateHash;
         internal int speedMultiplierParameterHash;
         internal int timeParameterHash;
         internal SimObjectAnimatorMotionRuntime runtime;
        }
        internal class SimObjectAnimatorMotionRuntime{
         internal SimObjectAnimatorMotion motion;
         internal bool isLooping;
         internal float multiplier;
         internal bool isActive;
         internal float normalizedTime;
         internal float previousNormalizedTime;
         internal int loopCount;
         internal int lastLoopCount;
         internal bool hasStarted;
         internal bool completed;
         internal bool interrupted;
        }
        internal void Build(SimObject simObject,SimObjectAnimatorEventReceiver eventReceiver){
         var motionsConfiguration=motionsConfigurationScriptableObject;
         this.simObject=simObject;
         this.eventReceiver=eventReceiver;
         eventReceiver.controller=this;
         motionsById =new(motionsConfiguration.motions.Count);
         statesByHash=new(motionsConfiguration.motions.Count);
         foreach(var motionDefinition in motionsConfiguration.motions){
          int motionId=Animator.StringToHash(motionDefinition.simMotion);
          int layerIndex=simObject.animator.GetLayerIndex(motionDefinition.animatorLayer);
          int stateHash=Animator.StringToHash(
           motionDefinition.animatorLayer+"."+motionDefinition.animatorStateOrBlendTree
          );
          var motion=new SimObjectAnimatorMotion{
           definition=motionDefinition,
           motionId=motionId,
           layerIndex=layerIndex,
           stateHash=stateHash,
           speedMultiplierParameterHash=Animator.StringToHash(motionDefinition.animatorStateSpeedMultiplier),
           timeParameterHash           =Animator.StringToHash(motionDefinition.animatorStateTimeParameter  ),
          };
          var motionRuntime=new SimObjectAnimatorMotionRuntime{
           motion=motion,
          };
          motion.runtime=motionRuntime;
          motionsById .Add(motionId ,motion);
          statesByHash.Add(stateHash,motion);
          if(!currentMotionsByLayer.ContainsKey(layerIndex)){
           currentMotionsByLayer.Add(layerIndex,new());
          }
         }
        }
        internal void OnAnimationEvent(int eventId){
         Logs.Debug(()=>"'OnAnimationEvent eventId':"+eventId);
        }
     internal readonly Dictionary<int,SimObjectAnimatorCurrentMotions>currentMotionsByLayer=new();
        internal class SimObjectAnimatorCurrentMotions{
         internal float layerWeight;
         internal bool isInTransition;
         internal SimObjectAnimatorMotionRuntime current;
         internal SimObjectAnimatorMotionRuntime next;
         internal SimObjectAnimatorMotionRuntime requested;
         internal bool hasPendingRequest;
        }
        internal void OnUpdate(){
         ProcessRequested();
         UpdateCurrent();
        }
        void ProcessRequested(){
         var animator=simObject.animator;
         foreach(var layer in currentMotionsByLayer){
          var currentMotions=layer.Value;
          if(!currentMotions.hasPendingRequest)continue;
          var runtime=currentMotions.requested;
          if(runtime==null)continue;
          var motion=runtime.motion;
          int layerIndex=motion.layerIndex;
          AnimatorStateInfo currentState=animator.GetCurrentAnimatorStateInfo(layerIndex);
          bool alreadyTarget=currentState.fullPathHash==motion.stateHash;
          if(!alreadyTarget&&animator.IsInTransition(layerIndex)){
           AnimatorStateInfo nextState=animator.GetNextAnimatorStateInfo(layerIndex);
           alreadyTarget=nextState.fullPathHash==motion.stateHash;
          }
          animator.SetFloat(motion.timeParameterHash,0f);
          if(!alreadyTarget){
           animator.CrossFade(
            motion.stateHash,
            motion.definition.transitionDuration,
            layerIndex
           );
          }
          currentMotions.hasPendingRequest=false;
         }
        }
        internal void UpdateCurrent(){
         var animator=simObject.animator;
         foreach(var layer in currentMotionsByLayer){
          int layerIndex=layer.Key;
          var currentMotions=layer.Value;
          AnimatorStateInfo currentState=animator.GetCurrentAnimatorStateInfo(layerIndex);
          currentMotions.layerWeight=animator.GetLayerWeight(layerIndex);
          currentMotions.current=null;
          if(statesByHash.TryGetValue(currentState.fullPathHash,out var currentMotion)){
           var currentRuntimeMotion=currentMotion.runtime;
           currentMotions.current=currentRuntimeMotion;
           UpdateRuntime(layerIndex,currentState,currentMotion,currentRuntimeMotion);
          }
          currentMotions.next=null;
          if(animator.IsInTransition(layerIndex)){
           AnimatorStateInfo nextState=animator.GetNextAnimatorStateInfo(layerIndex);
           if(statesByHash.TryGetValue(nextState.fullPathHash,out var nextMotion)){
            var nextRuntimeMotion=nextMotion.runtime;
            if(nextRuntimeMotion!=currentMotions.current){
             currentMotions.next=nextRuntimeMotion;
             UpdateRuntime(layerIndex,nextState,nextMotion,nextRuntimeMotion,true);
            }
           }
          }
         }
        }
        void UpdateRuntime(int layerIndex,AnimatorStateInfo state,SimObjectAnimatorMotion motion,SimObjectAnimatorMotionRuntime motionRuntime,bool isNext=false){
         var animator=simObject.animator;
         if(!isNext&&motionRuntime.isActive&&
            currentMotionsByLayer[layerIndex].requested==motionRuntime){
          if(!motionRuntime.hasStarted){
           motionRuntime.hasStarted=state.fullPathHash==motion.stateHash;
          }
          if(motionRuntime.hasStarted){
           motionRuntime.previousNormalizedTime=motionRuntime.normalizedTime;
           if(state.length>0f){
            motionRuntime.hasStarted=true;
            motionRuntime.normalizedTime+=
             Time.deltaTime/state.length*Mathf.Abs(state.speed)*motionRuntime.multiplier;
           }
           animator.SetFloat(motion.timeParameterHash,motionRuntime.normalizedTime);
           motionRuntime.lastLoopCount=motionRuntime.loopCount;
           motionRuntime.loopCount=Mathf.FloorToInt(motionRuntime.normalizedTime);
           bool wasCompleted=motionRuntime.completed;
           motionRuntime.completed=IsCompleted(state,motionRuntime);
           if(!wasCompleted&&motionRuntime.completed){
            motionRuntime.isActive=false;
           }
          }
         }
        }
        bool IsCompleted(AnimatorStateInfo state,SimObjectAnimatorMotionRuntime runtime){
         return!runtime.isLooping&&runtime.normalizedTime>=1f;
        }
        internal bool TryPlayMotion(string simMotion){
         int motionId=Animator.StringToHash(simMotion);
         return TryPlayMotion(motionId);
        }
        internal bool TryPlayMotion(int motionId){
         if(!motionsById.TryGetValue(motionId,out var motion)){
          return false;
         }
         var currentMotions=currentMotionsByLayer[motion.layerIndex];
         var previousRequested=currentMotions.requested;
         var runtime=motion.runtime;
         if(previousRequested==runtime&&runtime.isActive){
          return false;
         }
         if(previousRequested!=null){
          previousRequested.isActive=false;
          previousRequested.completed=false;
          previousRequested.interrupted=true;
         }
         if(currentMotions.current!=null&&
            currentMotions.current!=runtime&&
            currentMotions.current!=previousRequested){
          currentMotions.current.isActive=false;
          currentMotions.current.completed=false;
          currentMotions.current.interrupted=true;
         }
         if(currentMotions.next!=null&&
            currentMotions.next!=runtime&&
            currentMotions.next!=previousRequested&&
            currentMotions.next!=currentMotions.current){
          currentMotions.next.isActive=false;
          currentMotions.next.completed=false;
          currentMotions.next.interrupted=true;
         }
         currentMotions.requested=runtime;
         runtime.isActive=true;
         runtime.multiplier=simObject.animator.GetFloat(motion.speedMultiplierParameterHash);
         runtime.normalizedTime=0f;
         runtime.previousNormalizedTime=runtime.normalizedTime;
         runtime.loopCount=0;
         runtime.lastLoopCount=0;
         runtime.hasStarted=false;
         runtime.completed=false;
         runtime.interrupted=false;
         currentMotions.hasPendingRequest=true;
         return true;
        }
        internal bool IsMotionPlaying(string simMotion){
         return IsMotionPlaying(Animator.StringToHash(simMotion));
        }
        internal bool IsMotionPlaying(int motionId){
         if(!motionsById.TryGetValue(motionId,out var motion)){
          return false;
         }
         if(!currentMotionsByLayer.TryGetValue(motion.layerIndex,out var currentMotions)){
          return false;
         }
         var runtime=motion.runtime;
         return runtime.isActive&&
                (currentMotions.current==runtime||
                 currentMotions.next   ==runtime);
        }
        internal bool IsMotionCompleted(string simMotion){
         int motionId=Animator.StringToHash(simMotion);
         return IsMotionCompleted(motionId);
        }
        internal bool IsMotionCompleted(int motionId){
         if(!motionsById.TryGetValue(motionId,out var motion)){
          return false;
         }
         Logs.Debug(()=>"IsMotionCompleted:"+motion.definition.simMotion+":"+motion.runtime.completed);
         return motion.runtime.completed;
        }
    }
}