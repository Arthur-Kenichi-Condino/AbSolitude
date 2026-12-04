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
          };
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
         internal SimObjectAnimatorMotion current;
         internal SimObjectAnimatorMotion next;
        }
        internal void OnUpdate(){
         UpdateCurrentMotions();
        }
        internal void UpdateCurrentMotions(){
         var animator=simObject.animator;
         foreach(var layer in currentMotionsByLayer){
          int layerIndex=layer.Key;
          var currentMotions=layer.Value;
          AnimatorStateInfo currentState=animator.GetCurrentAnimatorStateInfo(layerIndex);
          statesByHash.TryGetValue(currentState.fullPathHash,out currentMotions.current);
          currentMotions.next=null;
          if(animator.IsInTransition(layerIndex)){
           AnimatorStateInfo nextState=animator.GetNextAnimatorStateInfo(layerIndex);
           if(statesByHash.TryGetValue(nextState.fullPathHash,out var nextMotion)){
            if(nextMotion!=currentMotions.current){
             currentMotions.next=nextMotion;
            }
           }
          }
         }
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
         return currentMotions.current==motion||
                currentMotions.next==motion;
        }
        internal bool TryPlayMotion(string simMotion,float transitionDuration=0.05f){
         int motionId=Animator.StringToHash(simMotion);
         return TryPlayMotion(motionId,transitionDuration);
        }
        internal bool TryPlayMotion(int motionId,float transitionDuration=0.05f){
         if(!motionsById.TryGetValue(motionId,out var motion)){
          return false;
         }
         simObject.animator.CrossFade(
          motion.stateHash,
          transitionDuration,
          motion.layerIndex
         );
         return true;
        }
        internal bool IsMotionCompleted(string simMotion){
         int motionId=Animator.StringToHash(simMotion);
         return IsMotionCompleted(motionId);
        }
        internal bool IsMotionCompleted(int motionId){
         if(!motionsById.TryGetValue(motionId,out var motion)){
          return false;
         }
         var animator=simObject.animator;
         AnimatorStateInfo stateInfo=animator.GetCurrentAnimatorStateInfo(motion.layerIndex);
         return stateInfo.fullPathHash==motion.stateHash&&
                !animator.IsInTransition(motion.layerIndex)&&
                stateInfo.normalizedTime>=1f;
        }
    }
}