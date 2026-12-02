using System.Collections.Generic;
using UnityEngine;
namespace AKCondinoO.UIObjects{
    internal class UIForm:MonoBehaviour{
     internal Canvas canvas;
     internal MinimizedButtonUserControl minimized;
     internal WindowUserControl window;
     internal readonly HashSet<UIUserControl>userControls=new();
        void Awake(){
         if(UISystem.singleton!=null){
          UISystem.singleton.AddWindow(this);
         }
        }
        #if UNITY_EDITOR
        [ContextMenu("AKCondinoO/On Editor/Build UI")]
        private void OnEditorInspectorBuildUI(){
         OnAddWindow(true);
        }
        #endif
        internal virtual void OnAddWindow(bool editor=false){
         canvas=GetComponentInParent<Canvas>(true);
         minimized=GetComponentInChildren<MinimizedButtonUserControl>(true);
         minimized.OnAwake(this);
         if(!editor)userControls.Add(minimized);
         window=GetComponentInChildren<WindowUserControl>(true);
         window.OnAwake(this);
         if(!editor)userControls.Add(window);
        }
        internal virtual void ManualUpdate(){
         foreach(var userControl in userControls){
          userControl.OnManualUpdate();
         }
        }
    }
}