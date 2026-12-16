using System;
using System.Collections.Generic;
using UnityEngine;
namespace AKCondinoO.SimObjects{
    [CreateAssetMenu(
     fileName="SimObjectAnimatorMotionsConfiguration",
     menuName="AKCondinoO/SimObjects/Animation/Animator Motions Configuration"
    )]
    internal class SimObjectAnimatorMotionsConfiguration:ScriptableObject{
     [SerializeField]internal string defaultAnimatorLayer;
     [SerializeField]internal string defaultAnimatorStateOrBlendTree;
     [SerializeField]internal float defaultSimMotionTime;
     [SerializeField]internal List<SimObjectAnimatorMotionDefinition>motions=new();
    }
    [Serializable]internal class SimObjectAnimatorMotionDefinition{
     [SerializeField]internal string simMotion;
     [SerializeField]internal string animatorLayer;
     [SerializeField]internal string animatorStateOrBlendTree;
     [SerializeField]internal string animatorStateSpeedMultiplier;
     [SerializeField]internal string animatorStateTimeParameter;
     [SerializeField]internal float transitionDuration=.05f;
     [SerializeField]internal List<SimObjectAnimatorMotionEventDefinition>events=new();
    }
    [Serializable]internal class SimObjectAnimatorMotionEventDefinition{
     [SerializeField]internal SimObjectAnimatorEventId eventId;
     [SerializeField,Range(0f,1f)]internal float normalizedTime;
     [SerializeField]internal List<SimObjectAnimatorCollisionGroupEvent>collisionGroupEvents;
        internal enum SimObjectAnimatorEventId:int{
         OpenStart=0,OpenEnd=1,CloseStart=2,CloseEnd=3,
        }
    }
}