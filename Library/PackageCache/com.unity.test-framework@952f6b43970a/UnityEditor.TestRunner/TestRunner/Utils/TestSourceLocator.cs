using System;
using System.IO;
using System.Reflection;

namespace UnityEditor.TestTools.TestRunner
{
    // Reporting asks for a location once per finished test, so a lookup must not read files from disk each time.
    internal class TestSourceLocator : ITestSourceLocator
    {
        static ITestSourceLocator s_Instance;

        readonly IMonoCecilHelper m_DebugInfoReader;

        internal Func<Type, string> findScriptPath = FindScriptPath;

        // Shared so every caller reuses the debug information already read in this domain
        internal static ITestSourceLocator Instance => s_Instance ?? (s_Instance = new TestSourceLocator());

        TestSourceLocator()
            : this(CreateDebugInfoReader())
        {
        }

        internal TestSourceLocator(IMonoCecilHelper debugInfoReader)
        {
            m_DebugInfoReader = debugInfoReader;
        }

        public IFileOpenInfo GetSourceLocation(Type type, MethodInfo method)
        {
            // An inherited test's metadata token belongs to the assembly of the type that declares it
            var declaringType = method.DeclaringType ?? type;

            var fileOpenInfo = m_DebugInfoReader.TryGetCecilFileOpenInfo(declaringType, method);
            if (string.IsNullOrEmpty(fileOpenInfo.FilePath))
                fileOpenInfo.FilePath = findScriptPath(GetOutermostType(declaringType)) ?? string.Empty;

            if (fileOpenInfo.FilePath.Contains("Assets"))
                fileOpenInfo.FilePath = ToProjectRelativePath(fileOpenInfo.FilePath);

            return fileOpenInfo;
        }

        internal static string ToProjectRelativePath(string filePath)
        {
            return string.IsNullOrEmpty(filePath) ? string.Empty : Path.GetRelativePath(Directory.GetCurrentDirectory(), filePath);
        }

        static IMonoCecilHelper CreateDebugInfoReader()
        {
            return new PortablePdbSourceLocator();
        }

        // A nested test class lives in the script of its outermost type
        static Type GetOutermostType(Type type)
        {
            while (type.DeclaringType != null)
                type = type.DeclaringType;
            return type;
        }

        static string FindScriptPath(Type type)
        {
            var script = MonoScript.FromType(type);
            return script != null ? AssetDatabase.GetAssetPath(script) : string.Empty;
        }
    }
}
