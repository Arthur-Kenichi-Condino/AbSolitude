using System;
using System.Reflection;

namespace UnityEditor.TestTools.TestRunner
{
    internal interface ITestSourceLocator
    {
        IFileOpenInfo GetSourceLocation(Type type, MethodInfo method);
    }
}
