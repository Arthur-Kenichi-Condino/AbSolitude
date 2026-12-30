using System;
using System.Collections.Generic;
using UnityEngine;
namespace AKCondinoO.EditorTools.ExternalJunctions{
    [CreateAssetMenu(
     fileName="ExternalJunctions",
     menuName="AKCondinoO/Bootstrap/ExternalJunctions"
    )]
    public sealed class ExternalJunctionSettings:ScriptableObject{
     [Serializable]public sealed class JunctionEntry{
      public string name;
      public bool enabled=true;
      public string linkPath;
      public string targetPath;
      public bool addToGitIgnore=true;
     }
     [Header("initialization")]
     [SerializeField]private bool initializeOnLoad=true;
     [Header("junctions")]
     [SerializeField]private List<JunctionEntry>junctions=new();
     public bool doInitializeOnLoad=>initializeOnLoad;
     public IReadOnlyList<JunctionEntry>junctionsList=>junctions;
    }
}