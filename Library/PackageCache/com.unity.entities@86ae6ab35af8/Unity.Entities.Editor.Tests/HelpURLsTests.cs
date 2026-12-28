using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Unity.Entities.Editor.Tests
{
    class HelpURLsTests
    {
        const string k_PackageName = "com.unity.entities";
        const string k_PackageDocsPrefix = "https://docs.unity3d.com/Packages/" + k_PackageName + "@";

        static List<Type> GetPackageComponentTypes()
        {
            return TypeCache.GetTypesDerivedFrom<MonoBehaviour>()
                .Where(t => t.IsPublic && !t.IsAbstract && !t.IsGenericTypeDefinition)
                .Where(t => !t.Assembly.GetName().Name.Contains("Test") && t.Assembly.GetName().Name != "DocCodeSamples")
                .Where(t => PackageInfo.FindForAssembly(t.Assembly)?.name == k_PackageName)
                .OrderBy(t => t.FullName)
                .ToList();
        }

        static string GetHelpURL(Type type)
        {
            return type.GetCustomAttribute<HelpURLAttribute>(true)?.URL;
        }

        [Test]
        public void Components_HaveEntitiesHelpURL()
        {
            var types = GetPackageComponentTypes();
            Assume.That(types, Does.Contain(typeof(StaticOptimizeEntity)), "GetPackageComponentTypes filter has broken");

            var missing = types
                .Where(t => GetHelpURL(t) == null || !GetHelpURL(t).StartsWith(k_PackageDocsPrefix))
                .Select(t => $"{t.FullName}: {GetHelpURL(t) ?? "no HelpURL"}")
                .ToList();
            Assert.IsEmpty(missing, $"Add [EntitiesHelpURL] to these components:\n{string.Join("\n", missing)}");
        }
    }
}
