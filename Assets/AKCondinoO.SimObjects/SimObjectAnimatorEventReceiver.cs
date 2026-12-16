using UnityEngine;
namespace AKCondinoO.SimObjects{
    internal class SimObjectAnimatorEventReceiver:MonoBehaviour{
     internal SimObjectAnimatorController controller;
        internal void OnAnimatorEvent(int eventId){
         controller.OnAnimationEvent(eventId,true,null);
        }
    }
}