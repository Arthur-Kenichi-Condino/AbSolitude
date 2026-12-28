using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using UnityEngine;

namespace UnityEditor.TestTools.TestRunner
{
    // Finds the first line of a test method in the portable PDB of its assembly, reading each PDB once.
    // The cache is never invalidated because a recompile always reloads the domain, which discards the instance.
    internal class PortablePdbSourceLocator : IMonoCecilHelper
    {
        readonly Dictionary<string, PdbIndex> m_Indices = new Dictionary<string, PdbIndex>();

        public IFileOpenInfo TryGetCecilFileOpenInfo(Type type, MethodInfo methodInfo)
        {
            var fileOpenInfo = new FileOpenInfo();
            var assemblyPath = type.Assembly.GetLoadedAssemblyPath();
            if (string.IsNullOrEmpty(assemblyPath))
                return fileOpenInfo;

            if (!m_Indices.TryGetValue(assemblyPath, out var index))
            {
                index = PdbIndex.Load(Path.ChangeExtension(assemblyPath, ".pdb"));
                m_Indices[assemblyPath] = index;
            }

            index?.TryGetFirstSequencePoint(methodInfo.MetadataToken, fileOpenInfo);
            return fileOpenInfo;
        }

        class PdbIndex
        {
            readonly MetadataReaderProvider m_Provider;
            readonly MetadataReader m_Reader;
            Dictionary<MethodDefinitionHandle, MethodDefinitionHandle> m_StateMachinesByKickOffMethod;

            PdbIndex(MetadataReaderProvider provider)
            {
                m_Provider = provider;
                m_Reader = m_Provider.GetMetadataReader();
            }

            // Read into memory so no file handle stays open on a PDB that the next compile overwrites
            public static PdbIndex Load(string pdbPath)
            {
                try
                {
                    if (!File.Exists(pdbPath))
                        return null;

                    var stream = new MemoryStream(File.ReadAllBytes(pdbPath), false);
                    return new PdbIndex(MetadataReaderProvider.FromPortablePdbStream(stream));
                }
                catch (Exception)
                {
                    return null;
                }
            }

            public void TryGetFirstSequencePoint(int metadataToken, IFileOpenInfo fileOpenInfo)
            {
                var handle = MetadataTokens.EntityHandle(metadataToken);
                if (handle.Kind != HandleKind.MethodDefinition)
                    return;

                var method = (MethodDefinitionHandle)handle;
                if (method.IsNil || MetadataTokens.GetRowNumber(method) > m_Reader.MethodDebugInformation.Count)
                    return;

                var debugInfo = m_Reader.GetMethodDebugInformation(method);

                // A method using yield or async keeps its sequence points on the generated state machine
                if (debugInfo.SequencePointsBlob.IsNil)
                {
                    if (!GetStateMachinesByKickOffMethod().TryGetValue(method, out var stateMachine))
                        return;
                    debugInfo = m_Reader.GetMethodDebugInformation(stateMachine);
                }

                foreach (var sequencePoint in debugInfo.GetSequencePoints())
                {
                    if (sequencePoint.IsHidden)
                        continue;

                    fileOpenInfo.FilePath = m_Reader.GetString(m_Reader.GetDocument(sequencePoint.Document).Name);
                    fileOpenInfo.LineNumber = sequencePoint.StartLine;
                    return;
                }
            }

            Dictionary<MethodDefinitionHandle, MethodDefinitionHandle> GetStateMachinesByKickOffMethod()
            {
                if (m_StateMachinesByKickOffMethod != null)
                    return m_StateMachinesByKickOffMethod;

                m_StateMachinesByKickOffMethod = new Dictionary<MethodDefinitionHandle, MethodDefinitionHandle>();
                foreach (var handle in m_Reader.MethodDebugInformation)
                {
                    var kickOffMethod = m_Reader.GetMethodDebugInformation(handle).GetStateMachineKickoffMethod();
                    if (!kickOffMethod.IsNil && !m_StateMachinesByKickOffMethod.ContainsKey(kickOffMethod))
                        m_StateMachinesByKickOffMethod[kickOffMethod] = handle.ToDefinitionHandle();
                }

                return m_StateMachinesByKickOffMethod;
            }
        }
    }
}
