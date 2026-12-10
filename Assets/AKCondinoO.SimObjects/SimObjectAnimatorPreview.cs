#if UNITY_EDITOR
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.Playables;
    using UnityEngine.Animations;
    using AKCondinoO.Bootstrap;
    using System.Collections.Generic;
    namespace AKCondinoO.SimObjects{
        internal class SimObjectAnimatorPreview{
         PlayableGraph graph;
         AnimatorControllerPlayable controllerPlayable;
         AnimationPlayableOutput output;
         Animator currentAnimator;
         readonly List<AnimatorClipInfo>clipInfos=new();
            internal bool OnPreview(
             Animator animator,
             string stateName,
             int layerIndex,
             float normalizedTime
            ){
             if(currentAnimator!=null&&animator!=currentAnimator){
              StopGraph();
             }
             if(currentAnimator==null&&!StartGraph(animator)){
              return false;
             }
             int stateHash=Animator.StringToHash(stateName);
             if(!animator.HasState(layerIndex,stateHash)){
              return false;
             }
             controllerPlayable.Play(
              stateHash,
              layerIndex,
              normalizedTime
             );
             graph.Play();
             graph.Evaluate(0f);
             clipInfos.Clear();
             controllerPlayable.GetCurrentAnimatorClipInfo(
              layerIndex,
              clipInfos
             );
             if(clipInfos.Count>1){
              AnimationMode.BeginSampling();
              AnimationMode.SamplePlayableGraph(
               graph,
               0,
               0f
              );
              AnimationMode.EndSampling();
             }else if(clipInfos.Count>0){
              var clip=clipInfos[0].clip;
              if(clip!=null){
               AnimationMode.BeginSampling();
               AnimationMode.SampleAnimationClip(
                animator.gameObject,
                clip,
                clip.length*normalizedTime
               );
               AnimationMode.EndSampling();
              }
             }
             SceneView.RepaintAll();
             return true;
            }
            bool StartGraph(Animator animator){
             if(animator==null||animator.runtimeAnimatorController==null)
              return false;
             if(!AnimationMode.InAnimationMode())
              AnimationMode.StartAnimationMode();
             if(!graph.IsValid()){
              graph=PlayableGraph.Create("SimObject Animator Preview Graph");
              graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
              controllerPlayable=AnimatorControllerPlayable.Create(
               graph,
               animator.runtimeAnimatorController
              );
              output=AnimationPlayableOutput.Create(
               graph,
               "Animation",
               animator
              );
              output.SetSourcePlayable(controllerPlayable);
              output.SetWeight(1f);
              currentAnimator=animator;
             }
             return graph.IsValid();
            }
            void StopGraph(){
             if(AnimationMode.InAnimationMode())
              AnimationMode.StopAnimationMode();
             SceneView.RepaintAll();
             if(graph.IsValid())
              graph.Destroy();
             controllerPlayable=default;
             output=default;
             currentAnimator=null;
            }
            internal void OnStop(){
             StopGraph();
            }
        }
    }
#endif