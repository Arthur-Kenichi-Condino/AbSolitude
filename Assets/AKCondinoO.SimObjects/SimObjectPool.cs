using AKCondinoO.Bootstrap;
using System.Collections.Generic;
using UnityEngine;
namespace AKCondinoO.SimObjects{
    internal abstract class SimObjectPoolBase{
     internal abstract SimObject prefab{get;}
    }
    internal class SimObjectPool<T>:SimObjectPoolBase where T:SimObject{
     private readonly MonoPool<T>pool;
     internal readonly T poolPrefab;
     internal override SimObject prefab=>poolPrefab;
     private readonly Transform parent;
        internal SimObjectPool(T prefab,Transform parent=null){
         poolPrefab=prefab;
         this.parent=parent;
         pool=new(prefab,parent);
        }
        internal T Rent(){
         T item=pool.Rent();
         return item;
        }
        internal void Return(T item){
         pool.Return(item);
        }
        internal void Destroy(bool destroy=false){
         pool.Destroy(destroy);
        }
    }
}