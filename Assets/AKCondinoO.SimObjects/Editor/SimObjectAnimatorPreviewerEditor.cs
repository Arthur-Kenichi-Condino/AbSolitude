#if UNITY_EDITOR
    using UnityEditor;
    using UnityEngine;
    namespace AKCondinoO.SimObjects{
        [CustomEditor(typeof(SimObjectAnimatorPreviewer))]
        internal class SimObjectAnimatorPreviewerEditor:Editor{
            public override void OnInspectorGUI(){
             var previewer=(SimObjectAnimatorPreviewer)target;
             serializedObject.Update();
             EditorGUI.BeginChangeCheck();
             EditorGUILayout.PropertyField(serializedObject.FindProperty("stateName"));
             EditorGUILayout.PropertyField(serializedObject.FindProperty("layerIndex"));
             EditorGUILayout.PropertyField(serializedObject.FindProperty("normalizedTime"));
             bool changed=EditorGUI.EndChangeCheck();
             serializedObject.ApplyModifiedProperties();
             EditorGUILayout.Space();
             if(GUILayout.Button("Preview"))
              previewer.Preview();
             if(GUILayout.Button("Stop"))
              previewer.Stop();
            }
        }
    }
#endif