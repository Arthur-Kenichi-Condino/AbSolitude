using System;
using UnityEngine;
using UnityEngine.UI;
namespace AKCondinoO.UIObjects{
    internal class PinToggle:MonoBehaviour{
     private WindowUserControl window;
     private Toggle toggle;
        internal void OnAwake(WindowUserControl window){
         this.window=window;
         toggle=GetComponent<Toggle>();
         toggle.onValueChanged.AddListener(OnToggleChanged);
        }
        private void OnToggleChanged(bool isOn){
         if(window==null)return;
         if(!Application.isPlaying){return;}
         if(isOn){
          UISystem.singleton.windowDockManager.Pin  (window.minimized,window,((RectTransform)transform).position);
         }else{
          UISystem.singleton.windowDockManager.Unpin(window.minimized,window,((RectTransform)transform).position);
         }
        }
    }
}