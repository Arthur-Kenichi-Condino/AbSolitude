using AKCondinoO.SimObjects;
using UnityEngine;
namespace AKCondinoO.SimActors{
    internal class SimActorFactory<T>:SimObjectFactory<T>where T:SimActor{
        internal SimActorFactory(T prefab,Transform parent=null):base(prefab,parent){
        }
    }
}