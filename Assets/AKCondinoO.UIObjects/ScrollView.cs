using UnityEngine;
namespace AKCondinoO.UIObjects{
    internal class ScrollView:MonoBehaviour{
     private WindowUserControl window;
     [SerializeField]internal RectTransform scrollbarHorizontal;
     [SerializeField]internal RectTransform scrollbarVertical;
        internal void OnAwake(WindowUserControl window){
         this.window=window;
        }
    }
}