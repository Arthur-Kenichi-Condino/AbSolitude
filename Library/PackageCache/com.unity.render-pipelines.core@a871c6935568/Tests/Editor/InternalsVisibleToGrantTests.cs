using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.Assemblies;

namespace UnityEngine.Rendering.Tests
{
    class InternalsVisibleToGrantTests
    {
        // A grant in Runtime/Export/AssemblyInfo.cs or Editor/Mono/AssemblyInfo/AssemblyInfo.cs shows up on every module
        const int k_MaxListedGranters = 10;

        static readonly string[] k_GuardedAssemblies =
        {
            "Unity.RenderPipelines.Core.Runtime",
            "Unity.RenderPipelines.Core.Editor",
            "Unity.RenderPipelines.Core.Runtime.Shared",
            "Unity.RenderPipelines.Core.Editor.Shared",
            "Unity.RenderPipelines.Core.Editor.CLI",
            "Unity.RenderPipelines.GPUDriven.Runtime",
            "Unity.UnifiedRayTracing.Runtime",
            "Unity.SurfaceCache.Runtime",
            "Unity.PathTracing.Runtime",
            "Unity.InternalAPIEngineBridge.RenderPipelines.Core.Runtime",
            "Unity.InternalAPIEngineBridge.RenderPipelines.Core.Editor",
            "Unity.InternalAPIEngineBridge.ObjectDispatcher.Runtime",
        };

        // Adding an entry requires SRP Core team sign-off.
        static readonly string[] k_AllowedGrants =
        {
            "UnityEngine.MetalFXModule -> Unity.RenderPipelines.Core.Runtime",
            "UnityEngine.CoreModule -> Unity.RenderPipelines.GPUDriven.Runtime",
            "UnityEngine.ManagedKernelModule -> Unity.RenderPipelines.GPUDriven.Runtime",
            "UnityEngine.TerrainModule -> Unity.RenderPipelines.GPUDriven.Runtime",
            "UnityEngine.CoreModule -> Unity.InternalAPIEngineBridge.RenderPipelines.Core.Runtime",
            "UnityEditor.CoreModule -> Unity.InternalAPIEngineBridge.RenderPipelines.Core.Runtime",
            "UnityEngine.UIElementsModule -> Unity.InternalAPIEngineBridge.RenderPipelines.Core.Runtime",
            "UnityEngine.WindowingModule -> Unity.InternalAPIEngineBridge.RenderPipelines.Core.Runtime",
            "UnityEditor.CoreModule -> Unity.InternalAPIEngineBridge.RenderPipelines.Core.Editor",
            "UnityEditor.QuickSearchModule -> Unity.InternalAPIEngineBridge.RenderPipelines.Core.Editor",
            "UnityEngine.UIElementsModule -> Unity.InternalAPIEngineBridge.RenderPipelines.Core.Editor",
            "UnityEngine.CoreModule -> Unity.InternalAPIEngineBridge.ObjectDispatcher.Runtime",
        };

        static bool IsEngineAssembly(Assembly assembly)
        {
            if (assembly.IsDynamic)
                return false;

            var path = assembly.GetLoadedAssemblyPath();
            if (string.IsNullOrEmpty(path))
                return false;

            var contentsPath = Path.GetFullPath(EditorApplication.applicationContentsPath);
            return Path.GetFullPath(path).StartsWith(contentsPath, StringComparison.OrdinalIgnoreCase);
        }

        static List<string> GetEngineGranters(string recipient)
        {
            var granters = new List<string>();
            foreach (var assembly in CurrentAssemblies.GetLoadedAssemblies())
            {
                if (!IsEngineAssembly(assembly))
                    continue;

                foreach (InternalsVisibleToAttribute attr in assembly.GetCustomAttributes(typeof(InternalsVisibleToAttribute), false))
                {
                    if (attr.AssemblyName.Split(',')[0].Trim() == recipient)
                    {
                        granters.Add(assembly.GetName().Name);
                        break;
                    }
                }
            }
            return granters;
        }

        [TestCaseSource(nameof(k_GuardedAssemblies))]
        public void NoUnexpectedEngineAssemblyExposesInternalsTo(string recipient)
        {
            var unexpected = new List<string>();
            foreach (var granter in GetEngineGranters(recipient))
            {
                var grant = granter + " -> " + recipient;
                if (Array.IndexOf(k_AllowedGrants, grant) < 0)
                    unexpected.Add(grant);
            }

            if (unexpected.Count == 0)
                return;

            var message = "These engine assemblies expose their internals via InternalsVisibleTo. Use public API instead, or contact SRP Core team for guidance if that's not possible:\n";
            if (unexpected.Count > k_MaxListedGranters)
            {
                message += string.Join("\n", unexpected.GetRange(0, k_MaxListedGranters)) +
                    $"\n...and {unexpected.Count - k_MaxListedGranters} more. A grant on this many modules usually comes from Runtime/Export/AssemblyInfo.cs or Editor/Mono/AssemblyInfo/AssemblyInfo.cs.";
            }
            else
            {
                message += string.Join("\n", unexpected);
            }
            Assert.Fail(message);
        }

        [Test]
        public void AllowedGrantsAreStillInUse()
        {
            var loaded = new HashSet<string>();
            foreach (var assembly in CurrentAssemblies.GetLoadedAssemblies())
                loaded.Add(assembly.GetName().Name);

            var actual = new List<string>();
            foreach (var recipient in k_GuardedAssemblies)
            {
                foreach (var granter in GetEngineGranters(recipient))
                    actual.Add(granter + " -> " + recipient);
            }

            // Granters that aren't loaded on this platform can't be checked
            var stale = new List<string>();
            foreach (var grant in k_AllowedGrants)
            {
                if (loaded.Contains(grant.Split(' ')[0]) && !actual.Contains(grant))
                    stale.Add(grant);
            }

            if (stale.Count > 0)
                Assert.Fail("Remove these entries from k_AllowedGrants:\n" + string.Join("\n", stale));
        }
    }
}
