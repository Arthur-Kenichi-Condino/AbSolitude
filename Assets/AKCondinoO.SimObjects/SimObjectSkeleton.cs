using AKCondinoO.Bootstrap;
using System.Collections.Generic;
using UnityEngine;
namespace AKCondinoO.SimObjects{
    internal class SimObjectSkeleton:MonoBehaviour{
     internal SimObject simObject;
     internal Transform armature=>simObject.armature;
     internal readonly Dictionary<string,Transform>anchorsById=new();
     internal readonly Dictionary<Transform,SimObjectSkeletonAnchorDefinition>anchorDefinitions=new();
        internal bool Setup(SimObject simObject,SimObjectSkeletonResolver prefabResolver){
         this.simObject=simObject;
         bool result=true;
         anchorsById.Clear();
         anchorDefinitions.Clear();
         foreach(var entry in prefabResolver.prefabAnchorPaths){
          Transform anchor=armature.Find(entry.Value);
          if(anchor==null){
           Logs.Error($"anchor path not found in instance:{entry.Key}({entry.Value})");
           result=false;
           break;
          }
          Logs.Debug(()=>$"anchor found in instance:{entry.Key}({entry.Value})");
          anchorsById.Add(entry.Key,anchor);
          anchorDefinitions.Add(anchor,prefabResolver.definitionById[entry.Key]);
         }
         if(!result){
          anchorsById.Clear();
          anchorDefinitions.Clear();
         }
         return result;
        }
        internal bool TryGetAnchor(string id,out Transform anchor){
         return anchorsById.TryGetValue(id,out anchor);
        }
    }
}