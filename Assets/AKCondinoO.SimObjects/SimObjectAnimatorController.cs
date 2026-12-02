using System.Collections.Generic;
using UnityEngine;
namespace AKCondinoO.SimObjects{
    public class SimObjectAnimatorController:MonoBehaviour{
     [SerializeField]internal SimObjectAnimatorMotionsConfiguration motionsConfigurationScriptableObject;
     internal SimObject simObject;
     Dictionary<int,SimObjectAnimatorMotionDefinition>motionsById;
     Dictionary<int,SimObjectAnimatorMotionDefinition>statesByHash;
        internal void Build(SimObject simObject){
         var motionsConfiguration=motionsConfigurationScriptableObject;
         this.simObject=simObject;
         motionsById =new(motionsConfiguration.motions.Count);
         statesByHash=new(motionsConfiguration.motions.Count);
         foreach(var motion in motionsConfiguration.motions){
          int motionId=Animator.StringToHash(motion.simMotion);
          int layerIndex=simObject.animator.GetLayerIndex(motion.animatorLayer);
          int stateHash=Animator.StringToHash(
           motion.animatorLayer+"."+motion.animatorStateOrBlendTree
          );
          motionsById .Add(motionId ,motion);
          statesByHash.Add(stateHash,motion);
         }
        }
    }
}