using AKCondinoO.Bootstrap;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using static AKCondinoO.UIObjects.UISystem;
namespace AKCondinoO.UIObjects{
    internal class WindowDockManager{
     internal readonly UISystem uiSystem;
        internal WindowDockManager(UISystem uiSystem){
         this.uiSystem=uiSystem;
        }
        internal void OnRegistration(UIForm windowRoot){
         var minimized=windowRoot.minimized;
         var window=windowRoot.window;
         minimized.RegisterWindow(window);
         window.RegisterMinimizedBtn(minimized);
         minimized.gameObject.SetActive(false);
        }
     private readonly Dictionary<WindowUserControl,MinimizedButtonUserControl>docked=new();
        internal void Minimize(MinimizedButtonUserControl minimized,WindowUserControl window,bool closeButton,Vector2 rawPosition=default){
         if(docked.ContainsKey(window)){
          return;
         }
         window   .OnMinimize(closeButton);
         minimized.OnMinimize(closeButton,rawPosition);
         window   .OnMinimized();
         minimized.OnMinimized();
         docked.Add(window,minimized);
        }
        internal void Restore(MinimizedButtonUserControl minimized,WindowUserControl window){
         if(!docked.TryGetValue(window,out _)){
          return;
         }
         minimized.OnRestore();
         window   .OnRestore();
         minimized.OnRestored();
         window   .OnRestored();
         docked.Remove(window);
        }
        internal void Pin  (MinimizedButtonUserControl minimized,WindowUserControl window,Vector2 rawPosition=default){
         Logs.Debug(()=>"'Pin'");
         window.OnPin();
        }
        internal void Unpin(MinimizedButtonUserControl minimized,WindowUserControl window,Vector2 rawPosition=default){
         Logs.Debug(()=>"'Unpin'");
         window.OnUnpin();
        }
        internal void OnManualUpdate(){
        }
    }
}