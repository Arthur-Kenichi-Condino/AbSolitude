using System;
using System.Collections.Generic;

using Unity.ProjectAuditor.Editor;
using Unity.ProjectAuditor.Editor.Core;
using Unity.ProjectAuditor.Editor.Modules;
using UnityEngine;
using UnityEngine.VFX;

namespace UnityEditor.VFX.Auditor
{
    class VfxAuditorExposedMeshReadWrite : GameObjectModuleAnalyzer
    {
        const string k_Id = "PAA7005";
        const string k_NamedObjectsPath = "m_PropertySheet.m_NamedObject.m_Array";

        static readonly Descriptor k_Descriptor = new(
            k_Id,
            "Visual Effect: Mesh requires Read/Write",
            Areas.Quality | Areas.Upgrade,
            "A Visual Effect component requires access to the vertex data of this Mesh on the CPU. In future versions of Unity, the build process will no longer automatically enable Read/Write for Meshes referenced by components requiring it.",
            "Enable Read/Write in the Mesh's import settings."
        )
        {
            MessageFormat = "Mesh '{0}' used by Visual Effect on '{1}' is not marked as Read/Write",
            Fixer = GameObjectModuleReadWriteAnalyzer.k_MeshNotReadWriteDescriptor.Fixer
        };

        readonly HashSet<EntityId> m_VisitedAssets = new HashSet<EntityId>(512);
        readonly HashSet<EntityId> m_OverriddenMeshes = new HashSet<EntityId>(512);
        readonly List<VFXExposedProperty> m_ExposedProperties = new List<VFXExposedProperty>();

        public override void Initialize(Action<Descriptor> registerDescriptor)
        {
            registerDescriptor(k_Descriptor);
        }

        public override void OnAnalysisStarted()
        {
            m_VisitedAssets.Clear();
            m_OverriddenMeshes.Clear();
        }

        public override IEnumerable<ReportItemBuilder> Analyze(GameObjectAnalysisContext context)
        {
            var visualEffect = context.GameObject.GetComponent<VisualEffect>();
            if (visualEffect == null || visualEffect.visualEffectAsset == null)
            {
                yield break;
            }

            visualEffect.visualEffectAsset.GetExposedProperties(m_ExposedProperties);
            foreach (var property in m_ExposedProperties)
            {
                if (property.type != typeof(Mesh) || !visualEffect.HasMesh(property.name))
                {
                    continue;
                }

                var mesh = visualEffect.GetMesh(property.name);
                if (mesh == null)
                {
                    // GetMesh returns null after the Mesh is reimported while the scene is open,
                    // even though HasMesh is still true. The serialized property sheet stays valid.
                    mesh = FindMeshInPropertySheet(visualEffect, property.name);
                    if (mesh == null)
                    {
                        continue;
                    }
                }

                if (mesh.isReadable)
                {
                    if (m_OverriddenMeshes.Add(mesh.GetEntityId()))
                    {
                        context.CreateOverride(AssetDatabase.GetAssetPath(mesh), GameObjectModuleReadWriteAnalyzer.k_ReadWriteEnabledDescriptorIds);
                    }

                    continue;
                }

                if (!m_VisitedAssets.Add(mesh.GetEntityId()))
                {
                    continue;
                }

                var issue = context
                    .CreateIssue(
                        IssueCategory.GameObject,
                        k_Id,
                        mesh.name,
                        context.GameObject.name)
                    .WithSeverity(Severity.Major)
                    .WithLocation(AssetDatabase.GetAssetPath(mesh))
                    .WithUpgradeProperties("6000.5", null, null);

                context.CreateOverride(issue, GameObjectModuleReadWriteAnalyzer.k_ReadWriteEnabledDescriptorIds);
                yield return issue;
            }
        }

        static Mesh FindMeshInPropertySheet(VisualEffect visualEffect, string propertyName)
        {
            using var serializedObject = new SerializedObject(visualEffect);
            var namedObjects = serializedObject.FindProperty(k_NamedObjectsPath);
            if (namedObjects == null)
            {
                return null;
            }

            for (var i = 0; i < namedObjects.arraySize; ++i)
            {
                var element = namedObjects.GetArrayElementAtIndex(i);
                if (element.FindPropertyRelative("m_Name")?.stringValue != propertyName)
                {
                    continue;
                }

                return element.FindPropertyRelative("m_Value")?.objectReferenceValue as Mesh;
            }

            return null;
        }
    }
}
