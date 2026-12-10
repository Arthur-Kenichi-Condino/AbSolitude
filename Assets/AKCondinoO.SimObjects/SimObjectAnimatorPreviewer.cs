using AKCondinoO.Bootstrap;
using UnityEngine;
namespace AKCondinoO.SimObjects{
    [ExecuteAlways]
    public class SimObjectAnimatorPreviewer:MonoBehaviour{
        #if UNITY_EDITOR
         [SerializeField]internal string stateName;
         [SerializeField]internal int layerIndex;
         [SerializeField,Range(0f,1f)]internal float normalizedTime;
         readonly SimObjectAnimatorPreview animatorPreview=new();
            void OnEnable(){
             UnityEditor.EditorApplication.playModeStateChanged+=OnPlayModeStateChanged;
            }
            void OnDisable(){
             UnityEditor.EditorApplication.playModeStateChanged-=OnPlayModeStateChanged;
             animatorPreview.OnStop();
            }
            void OnPlayModeStateChanged(UnityEditor.PlayModeStateChange state){
             if(state==UnityEditor.PlayModeStateChange.ExitingEditMode){
              animatorPreview.OnStop();
             }
            }
            public void Preview(){
             if(Application.isPlaying)
              return;
             animatorPreview.OnPreview(
              GetComponent<Animator>(),
              stateName,
              layerIndex,
              normalizedTime
             );
            }
            public void Stop(){
             if(Application.isPlaying)
              return;
             animatorPreview.OnStop();
            }
        #endif
    }
}