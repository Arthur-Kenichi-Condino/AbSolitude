using UnityEditor;
using UnityEngine;
namespace AKCondinoO.EditorTools.ExternalJunctions{
    [InitializeOnLoad]
    public static class ExternalJunctionInitializer{
     private const string sessionKey=
      "AKCondinoO.EditorTools.ExternalJunctions.Initialized";
     private static bool isRunning;
     static ExternalJunctionInitializer(){
      EditorApplication.delayCall+=Initialize;
     }
     private static void Initialize(){
      EditorApplication.delayCall-=Initialize;
      if(isRunning||SessionState.GetBool(sessionKey,false))return;
      isRunning=true;
      try{
       string[]guids=AssetDatabase.FindAssets(
        "t:ExternalJunctionSettings"
       );
       if(guids.Length!=1){
        Debug.LogError(
         "[ExternalJunctions]expected exactly one "+
         "ExternalJunctionSettings asset;found:"+guids.Length
        );
        return;
       }
       string assetPath=AssetDatabase.GUIDToAssetPath(guids[0]);
       ExternalJunctionSettings settings=
        AssetDatabase.LoadAssetAtPath<ExternalJunctionSettings>(
         assetPath
        );
       if(settings==null){
        Debug.LogError(
         "[ExternalJunctions]could not load settings asset:"+assetPath
        );
        return;
       }
       if(!settings.doInitializeOnLoad)return;
       SessionState.SetBool(sessionKey,true);
       int successCount=0;
       int failedCount=0;
       int skippedCount=0;
       bool needsRefresh=false;
       foreach(ExternalJunctionSettings.JunctionEntry entry
        in settings.junctionsList
       ){
        if(entry==null||!entry.enabled){
         skippedCount++;
         continue;
        }
        if(ExternalJunctionManager.CreateJunction(
         entry,
         out string error,
         out bool wasCreated
        )){
         successCount++;
         if(wasCreated)needsRefresh=true;
        }else{
         failedCount++;
         Debug.LogError(
          "[ExternalJunctions]failed to create junction '"+
          entry.name+"':"+error
         );
        }
       }
       if(!ExternalJunctionManager.UpdateGitIgnore(
        settings,
        out string gitIgnoreError
       )){
        Debug.LogError(
         "[ExternalJunctions]failed to update .gitignore:"+
         gitIgnoreError
        );
       }
       Debug.Log(
        "[ExternalJunctions]initialization completed"+
        ";success="+successCount+
        ";failed="+failedCount+
        ";skipped="+skippedCount
       );
       if(needsRefresh){
        AssetDatabase.Refresh();
       }
      }catch(System.Exception exception){
       Debug.LogException(exception);
      }finally{
       isRunning=false;
      }
     }
    }
}