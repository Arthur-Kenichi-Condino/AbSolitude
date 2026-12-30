using UnityEditor;
using UnityEngine;
namespace AKCondinoO.EditorTools.ExternalJunctions{
    public static class ExternalJunctionMenu{
        [MenuItem("AKCondinoO/ExternalJunctions/create junctions")]
        private static void CreateJunctions(){
         string[]guids=AssetDatabase.FindAssets("t:ExternalJunctionSettings");
         if(guids.Length!=1){
          Debug.LogError(
           "expected exactly one ExternalJunctionSettings asset;found:"+
           guids.Length
          );
          return;
         }
         string assetPath=AssetDatabase.GUIDToAssetPath(guids[0]);
         ExternalJunctionSettings settings=
          AssetDatabase.LoadAssetAtPath<ExternalJunctionSettings>(assetPath);
         if(settings==null){
          Debug.LogError("could not load ExternalJunctionSettings:"+assetPath);
          return;
         }
         int successCount=0;
         int failureCount=0;
         int skippedCount=0;
         foreach(ExternalJunctionSettings.JunctionEntry entry in settings.junctionsList){
          if(entry==null||!entry.enabled){
           skippedCount++;
           continue;
          }
          if(ExternalJunctionManager.CreateJunction(entry,out string error)){
           successCount++;
           Debug.Log("junction created or already correct:"+entry.name);
          }else{
           failureCount++;
           Debug.LogError(
            "junction creation failed:"+entry.name+"\n"+error
           );
          }
         }
         Debug.Log(
          "external junctions:success="+successCount+
          ";failed="+failureCount+
          ";skipped="+skippedCount
         );
         if(successCount>0)AssetDatabase.Refresh();
        }
        [MenuItem("AKCondinoO/ExternalJunctions/update .gitignore")]
        private static void UpdateGitIgnore(){
         string[]guids=AssetDatabase.FindAssets("t:ExternalJunctionSettings");
         if(guids.Length!=1){
          Debug.LogError(
           "expected exactly one ExternalJunctionSettings asset;found:"+
           guids.Length
          );
          return;
         }
         string assetPath=AssetDatabase.GUIDToAssetPath(guids[0]);
         ExternalJunctionSettings settings=
          AssetDatabase.LoadAssetAtPath<ExternalJunctionSettings>(assetPath);
         if(settings==null){
          Debug.LogError("could not load ExternalJunctionSettings:"+assetPath);
          return;
         }
         if(ExternalJunctionManager.UpdateGitIgnore(settings,out string error)){
          Debug.Log(".gitignore updated successfully for external junctions");
         }else{
          Debug.LogError(".gitignore update failed for external junctions:"+error);
         }
        }
    }
}