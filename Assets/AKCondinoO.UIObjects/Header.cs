using AKCondinoO.Bootstrap;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace AKCondinoO.UIObjects{
    internal class Header:MonoBehaviour{
     private WindowUserControl window;
     internal LayoutElement layoutElement;
     internal bool hidden=false;
        internal void OnAwake(WindowUserControl window){
         this.window=window;
         layoutElement=GetComponent<LayoutElement>();
        }
    }
}