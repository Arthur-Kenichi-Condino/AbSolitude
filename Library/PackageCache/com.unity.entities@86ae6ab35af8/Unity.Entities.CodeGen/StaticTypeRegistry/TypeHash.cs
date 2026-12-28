using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Mono.Cecil;
using Unity.Cecil.Awesome;
using static Unity.Entities.BuildUtils.MonoExtensions;

namespace Unity.Entities.CodeGen
{
    public class TypeHash
    {
        // http://www.isthe.com/chongo/src/fnv/hash_64a.c
        // with basis and prime:
        const ulong kFNV1A64OffsetBasis = 14695981039346656037;
        const ulong kFNV1A64Prime = 1099511628211;

        public static ulong FNV1A64(string text)
        {
            ulong result = kFNV1A64OffsetBasis;
            foreach (var c in text)
            {
                result = kFNV1A64Prime * (result ^ (byte)(c & 255));
                result = kFNV1A64Prime * (result ^ (byte)(c >> 8));
            }
            return result;
        }

        public static ulong FNV1A64(int val)
        {
            ulong result = kFNV1A64OffsetBasis;
            unchecked
            {
                result = (((ulong)(val & 0x000000FF) >>  0) ^ result) * kFNV1A64Prime;
                result = (((ulong)(val & 0x0000FF00) >>  8) ^ result) * kFNV1A64Prime;
                result = (((ulong)(val & 0x00FF0000) >> 16) ^ result) * kFNV1A64Prime;
                result = (((ulong)(val & 0xFF000000) >> 24) ^ result) * kFNV1A64Prime;
            }

            return result;
        }

        public static ulong CombineFNV1A64(ulong hash, params ulong[] values)
        {
            foreach (var value in values)
            {
                hash ^= value;
                hash *= kFNV1A64Prime;
            }

            return hash;
        }

        private static ulong HashType(TypeReference typeRef, Dictionary<TypeReference, ulong> cache)
        {
            var hash = HashTypeName(typeRef);
            var typeResolver = TypeResolver.For(typeRef);
            var typeDef = typeRef.Resolve();

            // UnityEngine objects have their own serialization mechanism so exclude hashing the type's
            // internals and just hash its name which is stable and important to how Entities will serialize.
            // Platform (BCL) value types are hashed by name only: this code resolves them against
            // reference assemblies whose private fields are replaced with dummies (e.g. Guid is a single
            // _dummyPrimitive there), so field walks can never agree with the runtime's metadata.
            // Must stay in sync with the reflection implementation in Unity.Entities/Types/TypeHash.cs.
            if (typeRef.IsArray
                || typeRef.IsGenericParameter
                || typeRef.IsPointer
                || typeDef.IsPrimitive
                || typeDef.IsEnum
                || typeDef.IsUnityEngineObject()
                || (typeRef.IsValueType() && IsPlatformAssembly(GetAssemblyName(typeRef))))
                return hash;

            hash = CombineFNV1A64(hash, HashVersionAttribute(typeRef));

            ulong fieldIndex = 0;
            foreach (var field in typeDef.Fields)
            {
                if (!field.IsStatic) // statics have no effect on data layout
                {
                    var fieldTypeRef = typeResolver.ResolveFieldType(field);
                    var fieldTypeDef = fieldTypeRef.Resolve();

                    ulong fieldTypeHash;
                    // matches the reflection implementation's Type.IsClass branch
                    if (!fieldTypeRef.IsValueType() && !fieldTypeDef.IsInterface)
                    {
                        fieldTypeHash = HashTypeName(fieldTypeRef);
                    }
                    else if (!cache.TryGetValue(fieldTypeRef, out fieldTypeHash))
                    {
                        // Classes can have cyclical type definitions so to prevent a potential stackoverflow
                        // we make all future occurence of fieldType resolve to the hash of its field type name
                        cache.Add(fieldTypeRef, HashTypeName(fieldTypeRef));
                        fieldTypeHash = HashType(fieldTypeRef, cache);
                        cache[fieldTypeRef] =  fieldTypeHash;
                    }

                    fieldTypeHash = CombineFNV1A64(fieldTypeHash, fieldIndex);

                    if (field.HasLayoutInfo)
                    {
                        var offset = field.Offset;
                        fieldTypeHash = CombineFNV1A64(fieldTypeHash, (ulong)offset);
                    }
                    hash = CombineFNV1A64(hash, fieldTypeHash);
                    fieldIndex++;
                }
            }

            // TODO: Enable this. Currently IL2CPP gives totally inconsistent results to Mono.
            /*
            if (typeDef.HasLayoutInfo)
            {
                var explicitSize = typeDef.ClassSize;
                if (explicitSize > 0)
                    hash = CombineFNV1A64(hash, (ulong)explicitSize);

                // Todo: Enable this. We cannot support Pack at the moment since a type's Packing will
                // change based on its field's explicit packing which will fail for Tiny mscorlib
                // as it's not in sync with dotnet
                //var packingSize = typeDef.PackingSize;
                //if (packingSize > 0)
                //    hash = CombineFNV1A64(hash, (ulong)packingSize);
            }
            */

            return hash;
        }

        public static ulong HashVersionAttribute(TypeReference typeRef)
        {
            int version = 0;
            // Walk the base chain to match the reflection implementation's GetCustomAttribute(inherit: true)
            for (var typeDef = typeRef.Resolve(); typeDef != null; typeDef = typeDef.BaseType?.Resolve())
            {
                var versionAttribute = typeDef.CustomAttributes.FirstOrDefault(ca => ca.AttributeType.FullName == "Unity.Entities.TypeManager/TypeVersionAttribute");
                if (versionAttribute != null)
                {
                    version = (int)versionAttribute.ConstructorArguments
                        .First(arg => arg.Type.MetadataType == MetadataType.Int32)
                        .Value;
                    break;
                }
            }

            return FNV1A64(version);
        }

        // Strong-name key tokens of .NET platform assemblies; must match Unity.Entities/Types/TypeHash.cs.
        // BCL types relocate between assemblies across runtimes (Mono mscorlib/System.dll vs CoreCLR
        // System.Private.CoreLib and its satellites), so all platform-signed assemblies hash as one identity.
        static readonly ulong[] kPlatformKeyTokens =
        {
            0xb77a5c561934e089, // ECMA (mscorlib, System, System.Core)
            0xb03f5f7f11d50a3a, // Microsoft (most CoreCLR System.* satellites)
            0xcc7b13ffcd2ddd51, // .NET Foundation (netstandard, System.Memory, System.Text.Json)
            0x7cec85d7bea7798e, // .NET Core (System.Private.CoreLib)
            0x31bf3856ad364e35, // WinFX (WindowsBase)
            0x0738eb9f132ed756, // Mono (Mono.Security, Mono.Posix)
        };

        static AssemblyNameReference GetAssemblyName(TypeReference typeRef)
        {
            // Prefer the resolved definition so type forwarders land on the defining assembly,
            // matching System.Reflection's Type.Assembly
            var typeDef = typeRef.Resolve();
            if (typeDef != null)
                return typeDef.Module.Assembly.Name;

            switch (typeRef.Scope)
            {
                case AssemblyNameReference assemblyNameReference: return assemblyNameReference;
                case ModuleDefinition moduleDefinition: return moduleDefinition.Assembly.Name;
                default: return typeRef.Module.Assembly.Name;
            }
        }

        static bool IsPlatformAssembly(AssemblyNameReference assemblyName)
        {
            var token = assemblyName.PublicKeyToken;
            if (token == null || token.Length != 8)
                return false;

            ulong tokenValue = 0;
            foreach (var b in token)
                tokenValue = (tokenValue << 8) | b;

            return Array.IndexOf(kPlatformKeyTokens, tokenValue) >= 0;
        }

        static string GetStableAssemblyName(TypeReference typeRef)
        {
            var assemblyName = GetAssemblyName(typeRef);
            return IsPlatformAssembly(assemblyName) ? "FrameworkAssembly" : assemblyName.Name;
        }

        private static ulong HashNamespace(TypeReference typeRef)
        {
            var hash = kFNV1A64OffsetBasis;

            // System.Reflection and Cecil don't report namespaces the same way so do an alternative:
            // Find the namespace of an un-nested parent type, then hash each of the nested children names
            if (typeRef.IsNested)
            {
                hash = CombineFNV1A64(hash, HashNamespace(typeRef.DeclaringType));
                hash = CombineFNV1A64(hash, FNV1A64(typeRef.DeclaringType.Name));
            }
            else if (!string.IsNullOrEmpty(typeRef.Namespace))
                hash = CombineFNV1A64(hash, FNV1A64(typeRef.Namespace));

            return hash;
        }

        private static ulong HashTypeName(TypeReference typeRef)
        {
            ulong hash = HashNamespace(typeRef);
            hash = CombineFNV1A64(hash, FNV1A64(typeRef.Name));
            hash = CombineFNV1A64(hash, FNV1A64(GetStableAssemblyName(typeRef)));
            if (typeRef.IsGenericInstance)
            {
                var gi = (GenericInstanceType)typeRef;
                foreach (var ga in gi.GenericArguments)
                {
                    if (ga.IsGenericParameter)
                        throw new ArgumentException($"Found GenericParameter in {typeRef.FullName}. This is not supported. Please correct your type to fully qualify its GenericArguments");
                    hash = CombineFNV1A64(hash, HashTypeName(ga));
                }
            }

            return hash;
        }

        struct TypeReferenceComparer : IEqualityComparer<TypeReference>
        {
            public bool Equals(TypeReference x, TypeReference y)
            {
                return x.FullName.Equals(y.FullName);
            }

            public int GetHashCode(TypeReference obj)
            {
                return obj.FullName.GetHashCode();
            }
        }

        // Our StableTypeHashes purpose is to provide a version linking serialized component data to its runtime representation
        // As such the type hash has a few requirements:
        // R0 - TypeHashes apply to types serialized by Unity.Entities. The internals of a UnityEngine.Object reference
        //      contained in a component must not have an effect on the type hash as the internals of the
        //      UnityEngine.Object reference are fine to change safely since they are serialized outside of Unity.Entities
        // R1 - Types with the same data layout, but are still different types, should have different hashes
        // R2 - If a type's data layout changes, so should the type hash. This includes:
        //      - Nested field's data layout changes (e.g. new member added)
        //      - FieldOffsets, explicit size, or pack alignment are changed
        //      - Different types of the same width swap places (e.g. uint to int)
        //      - NOTE: we cannot detect if fields of the same type swap (e.g. mInt1 to mInt2) This would be a semantic
        //        difference which the user should increase their component [TypeVersion(1)] attribute. We explicitly do
        //        not want to try to handle this case by hashing field names, as users do not control all field names,
        //        and field names have no effect on how we serialize and should not effect our hashes.
        // R3 - The hash should be user versioned should the semantics of a type change, but the data layout is unchanged
        // R4 - DOTS Runtime will rely on hashes generated from the editor (used in serialized data) and hashes generated
        //      during compilation. These hashes must match. This rule exists due to the non-obvious gotchas:
        //      - DOTS Runtime will swap out assemblies for 'tiny' versions, this means any hashing using the AssemblyName
        //        should be avoided or handled specially for the known swapped assemblies.
        //        - Of course this means Type.AssemblyQualifiedName should be avoided in hashes, but as well, closed-form
        //          generic types will include the assembly qualified name for GenericArguments in Type.FullName which will
        //          cause issues. e.g. typeof(ComponentWithGeneric.GenericField).FullName ==
        //          Unity.Entities.ComponentWithGeneric.GenericField`1[[System.Int32, mscorlib, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089]]
        //      - System.Reflection and Mono.Cecil will provide different Type names (they use a different format).
        //        Generating hashes from System.Reflection and to match hashes using Mono.Cecil must account for this difference
        public static ulong CalculateStableTypeHash(TypeReference typeRef)
        {
            // The version hash is combined inside HashType (after the name-only early-outs) so the
            // structure matches the reflection implementation in Unity.Entities/Types/TypeHash.cs exactly.
            return HashType(typeRef, new Dictionary<TypeReference, ulong>(new Unity.Cecil.Awesome.Comparers.TypeReferenceEqualityComparer()));
        }

        public static ulong CalculateMemoryOrdering(TypeReference typeRef, out bool HasCustomMemoryOrdering)
        {
            HasCustomMemoryOrdering = false;
            if (typeRef == null || TypeUtils.IsEntityType(typeRef))
            {
                return 0;
            }

            var typeDef = typeRef.Resolve();
            if (typeDef.CustomAttributes.Count > 0)
            {
                var forcedMemoryOrderAttribute = typeDef.CustomAttributes.FirstOrDefault(ca => ca.Constructor.DeclaringType.Name == "ForcedMemoryOrderingAttribute");
                if (forcedMemoryOrderAttribute != null)
                {
                    HasCustomMemoryOrdering = true;
                    ulong memoryOrder = (ulong)forcedMemoryOrderAttribute.ConstructorArguments
                        .First(arg => arg.Type.MetadataType == MetadataType.UInt64)
                        .Value;

                    return memoryOrder;
                }
            }

            return CalculateStableTypeHash(typeRef);
        }
    }
}
