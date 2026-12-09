using AKCondinoO.Bootstrap;
using System;
using System.Collections.Generic;
using UnityEngine;
namespace AKCondinoO.SimObjects{
    internal class SimObjectSkeletonResolver:MonoBehaviour{
     [SerializeField]internal SimObjectSkeletonConfiguration simObjectSkeletonConfiguration;
     internal readonly Dictionary<string,SimObjectSkeletonAnchorDefinition>definitionById=new();
     internal readonly Dictionary<string,Transform>prefabAnchorsById=new();
     internal readonly Dictionary<string,string>prefabAnchorPaths=new();
        internal bool Resolve(){
         var skeletonDefinition=simObjectSkeletonConfiguration.simObjectSkeleton;
         bool result=true;
         definitionById.Clear();
         prefabAnchorsById.Clear();
         prefabAnchorPaths.Clear();
         var rootAnchorDefinition=skeletonDefinition.rootAnchorDefinition;
         if(!TryResolve(transform.parent,rootAnchorDefinition,out var rootAnchor)){
          Logs.Error($"root anchor was not found");
          result=false;
         }else{
          definitionById.Add(rootAnchorDefinition.id,rootAnchorDefinition);
          prefabAnchorsById.Add(rootAnchorDefinition.id,rootAnchor);
          prefabAnchorPaths.Add(rootAnchorDefinition.id,rootAnchor.name);
          foreach(var anchorDefinition in skeletonDefinition.anchorDefinitions){
           if(anchorDefinition==null||string.IsNullOrWhiteSpace(anchorDefinition.id)){
            Logs.Error($"invalid anchor definition");
            result=false;
            break;
           }
           if(!TryResolve(rootAnchor,anchorDefinition,out var anchor)){
            if(anchorDefinition.required){
             Logs.Error($"required anchor not found:{anchorDefinition.id}({anchorDefinition.pathCanBeAnyOf})");
             result=false;
             break;
            }
            continue;
           }else{
            var transformPath=GetTransformPath(rootAnchor,anchor);
            if(string.IsNullOrWhiteSpace(transformPath)){
             if(anchorDefinition.required){
              Logs.Error($"required anchor transformPath is invalid:{anchorDefinition.id}({anchorDefinition.pathCanBeAnyOf})");
              result=false;
              break;
             }
             continue;
            }
            definitionById.Add(anchorDefinition.id,anchorDefinition);
            prefabAnchorsById.Add(anchorDefinition.id,anchor);
            prefabAnchorPaths.Add(anchorDefinition.id,transformPath);
           }
          }
         }
         if(!result){
          definitionById.Clear();
          prefabAnchorsById.Clear();
          prefabAnchorPaths.Clear();
         }
         return result;
        }
        internal bool TryResolve(
         Transform root,
         SimObjectSkeletonAnchorDefinition definition,
         out Transform anchor
        ){
         anchor=null;
         foreach(string path in definition.pathCanBeAnyOf){
          if(string.IsNullOrWhiteSpace(path))
           continue;
          string[]segments=path.Split('/');
          if(segments.Length==0)
           continue;
          for(int i=0;i<segments.Length;i++)
           segments[i]=segments[i].Trim();
          if(Array.Exists(segments,string.IsNullOrEmpty))
           continue;
          anchor=FindPathRecursive(root,segments);
          if(anchor!=null){
           var name=anchor.name;
           Logs.Debug(()=>$"found bone:{name} from path:{path}");
           return true;
          }
         }
         return false;
        }
        static Transform FindPathRecursive(Transform root,string[] path,int startIndex=0){
         if(root.name==path[startIndex]){
          Transform result=FindPathFrom(root,path,startIndex+1);
          if(result!=null)
           return result;
         }
         for(int i=0;i<root.childCount;i++){
          Transform result=FindPathRecursive(root.GetChild(i),path,startIndex);
          if(result!=null)
           return result;
         }
         return null;
        }
        static Transform FindPathFrom(Transform root,string[] path,int index){
         if(index>=path.Length)
          return root;
         for(int i=0;i<root.childCount;i++){
          Transform child=root.GetChild(i);
          if(child.name!=path[index])
           continue;
          Transform result=FindPathFrom(child,path,index+1);
          if(result!=null)
           return result;
         }
         return null;
        }
        static string GetTransformPath(Transform root,Transform target){
         string path=target.name;
         while(target.parent!=root){
          target=target.parent;
          if(target==null)
           return null;
          path=target.name+"/"+path;
         }
         return root.name+"/"+path;
        }
    }
}