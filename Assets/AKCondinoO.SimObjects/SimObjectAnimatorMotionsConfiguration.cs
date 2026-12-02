using System;
using System.Collections.Generic;
using UnityEngine;
namespace AKCondinoO.SimObjects{
    [CreateAssetMenu(
     fileName="SimObjectAnimatorMotionsConfiguration",
     menuName="AKCondinoO/Sims/Animation/Animator Motions Configuration"
    )]
    internal class SimObjectAnimatorMotionsConfiguration:ScriptableObject{
     [SerializeField]internal List<SimObjectAnimatorMotionDefinition>motions=new();
    }
    [Serializable]internal class SimObjectAnimatorMotionDefinition{
     [SerializeField]internal string simMotion;
     [SerializeField]internal string animatorLayer;
     [SerializeField]internal string animatorStateOrBlendTree;
    }
}