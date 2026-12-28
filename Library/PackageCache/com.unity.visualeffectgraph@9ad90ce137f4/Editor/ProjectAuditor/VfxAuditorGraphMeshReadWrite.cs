using System;
using System.Collections.Generic;
using System.IO;

using Unity.ProjectAuditor.Editor;
using Unity.ProjectAuditor.Editor.Core;
using Unity.ProjectAuditor.Editor.Modules;
using UnityEngine;

namespace UnityEditor.VFX.Auditor
{
    class VfxAuditorGraphMeshReadWrite : AssetsModuleAnalyzer
    {
        const string k_Id = "PAA7006";

        const string k_NamedObjectsPath = "m_Infos.m_PropertySheet.m_NamedObject.m_Array";

        static readonly Descriptor k_Descriptor = new(
            k_Id,
            "Visual Effect Asset: Mesh requires Read/Write",
            Areas.Quality | Areas.Upgrade,
            "A Visual Effect Asset requires access to the vertex data of this Mesh on the CPU. In future versions of Unity, the build process will no longer automatically enable Read/Write for Meshes referenced by components requiring it.",
            "Enable Read/Write in the Mesh's import settings."
        )
        {
            MessageFormat = "Mesh '{0}' used by Visual Effect Asset '{1}' is not marked as Read/Write",
            Fixer = GameObjectModuleReadWriteAnalyzer.k_MeshNotReadWriteDescriptor.Fixer
        };

        readonly HashSet<EntityId> m_VisitedAssets = new HashSet<EntityId>(512);
        readonly HashSet<EntityId> m_OverriddenMeshes = new HashSet<EntityId>(512);

        public override void Initialize(Action<Descriptor> registerDescriptor)
        {
            registerDescriptor(k_Descriptor);
        }

        public override void OnAnalysisStarted()
        {
            m_VisitedAssets.Clear();
            m_OverriddenMeshes.Clear();
        }

        public override IEnumerable<ReportItem> Analyze(AssetAnalysisContext context)
        {
            if (!VfxAuditorAssets.TryLoad(context.AssetPath, out var vfxAsset))
            {
                yield break;
            }

            using var serializedAsset = new SerializedObject(vfxAsset);
            var namedObjects = serializedAsset.FindProperty(k_NamedObjectsPath);
            if (namedObjects == null)
            {
                yield break;
            }

            for (var i = 0; i < namedObjects.arraySize; ++i)
            {
                var value = namedObjects.GetArrayElementAtIndex(i).FindPropertyRelative("m_Value");
                if (value?.objectReferenceValue is not Mesh mesh)
                {
                    continue;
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
                        IssueCategory.AssetIssue,
                        k_Id,
                        mesh.name,
                        Path.GetFileNameWithoutExtension(context.AssetPath))
                    .WithSeverity(Severity.Major)
                    .WithLocation(AssetDatabase.GetAssetPath(mesh))
                    .WithUpgradeProperties("6000.5", null, null);

                context.CreateOverride(issue, GameObjectModuleReadWriteAnalyzer.k_ReadWriteEnabledDescriptorIds);
                yield return issue;
            }
        }
    }
}
