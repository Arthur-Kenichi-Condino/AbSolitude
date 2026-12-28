#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using NUnit.Framework;
using TypeHelper = Unity.Entities.ImHexPatternEntitySceneBinaryWriter.TypeHelper;

namespace Unity.Entities.Tests
{
    class ImHexPatternTests
    {
        [TestCase("SimpleField", "SimpleField")]
        [TestCase("my.dotted.name", "my_dotted_name")]
        [TestCase("Outer+Inner", "Outer_Inner")]
        [TestCase("Name`1", "Name_1")]
        [TestCase("Has<Angle>Brackets", "Has_Angle_Brackets")]
        [TestCase("ptr*", "ptr")]
        public void GetImHexSupportedName_ReplacesSpecialChars(string input, string expected)
        {
            NUnit.Framework.Assert.AreEqual(expected, TypeHelper.GetImHexSupportedName(input));
        }

        [TestCase("float", "float_")]
        [TestCase("struct", "struct_")]
        [TestCase("enum", "enum_")]
        [TestCase("namespace", "namespace_")]
        [TestCase("padding", "padding_")]
        [TestCase("str", "str_")]
        [TestCase("return", "return_")]
        [TestCase("u8", "u8_")]
        [TestCase("s32", "s32_")]
        [TestCase("char", "char_")]
        [TestCase("union", "union_")]
        public void GetImHexSupportedName_AppendsUnderscore_ForReservedKeywords(string input, string expected)
        {
            NUnit.Framework.Assert.AreEqual(expected, TypeHelper.GetImHexSupportedName(input));
        }

        [Test]
        public void GetImHexSupportedName_TruncatesAtComma()
        {
            NUnit.Framework.Assert.AreEqual("System_Int32", TypeHelper.GetImHexSupportedName("System.Int32, mscorlib, Version=4.0.0.0"));
        }

        [Test]
        public void GetImHexSupportedName_TruncatesAtBracket()
        {
            NUnit.Framework.Assert.AreEqual("System_Collections_Generic_List_1", TypeHelper.GetImHexSupportedName("System.Collections.Generic.List`1[[System.Int32]]"));
        }

        [Test]
        public void GetImHexSupportedName_NullReturnsEmpty()
        {
            NUnit.Framework.Assert.AreEqual(string.Empty, TypeHelper.GetImHexSupportedName(null));
        }

        [Test]
        public void GetImHexSupportedFullName_UsesTypeFullName()
        {
            NUnit.Framework.Assert.AreEqual("Unity_Entities_Tests_EcsTestData", TypeHelper.GetImHexSupportedFullName(typeof(EcsTestData)));
        }

        [Test]
        public void GetWrittenTypeName_NonGenericStruct()
        {
            NUnit.Framework.Assert.AreEqual("Unity_Entities_Tests_EcsTestData", ImHexPatternEntitySceneBinaryWriter.GetWrittenTypeName(typeof(EcsTestData)));
        }

        [Test]
        public void GetWrittenTypeName_GenericType_ProducesValidImHexIdentifier()
        {
            var result = ImHexPatternEntitySceneBinaryWriter.GetWrittenTypeName(typeof(BlobAssetReference<int>));
            NUnit.Framework.Assert.That(result, Does.Not.Contain("<"));
            NUnit.Framework.Assert.That(result, Does.Not.Contain(">"));
            NUnit.Framework.Assert.That(result, Does.Not.Contain("`"));
            NUnit.Framework.Assert.That(result, Does.Not.Contain("."));
            NUnit.Framework.Assert.That(result, Does.Not.Contain("+"));
        }

        [Test]
        public void GetWrittenTypeName_GenericType_IncludesPrimitiveArgName()
        {
            var result = ImHexPatternEntitySceneBinaryWriter.GetWrittenTypeName(typeof(BlobAssetReference<float>));
            NUnit.Framework.Assert.That(result, Does.Contain("float"));
        }

        [Test]
        public void GetGenericTypeString_SingleArgGeneric()
        {
            var result = ImHexPatternEntitySceneBinaryWriter.GetGenericTypeString(typeof(BlobAssetReference<int>));
            NUnit.Framework.Assert.That(result, Does.Contain("BlobAssetReference"));
            NUnit.Framework.Assert.That(result, Does.Contain("s32"));
            NUnit.Framework.Assert.That(result, Does.Not.Contain("<"));
        }

        [Test]
        public void GetGenericTypeString_MultiArgGeneric()
        {
            var result = ImHexPatternEntitySceneBinaryWriter.GetGenericTypeString(typeof(Dictionary<string, int>));
            NUnit.Framework.Assert.That(result, Does.Contain("Dictionary"));
            NUnit.Framework.Assert.That(result, Does.Not.Contain("<"));
            NUnit.Framework.Assert.That(result, Does.Not.Contain(">"));
        }

        [Test]
        public void GetGenericTypeString_NestedGenericArgs()
        {
            var result = ImHexPatternEntitySceneBinaryWriter.GetGenericTypeString(typeof(BlobAssetReference<BlobArray<float>>));
            NUnit.Framework.Assert.That(result, Does.Not.Contain("<"));
            NUnit.Framework.Assert.That(result, Does.Not.Contain(">"));
        }

        [Test]
        public void GetImHexPatternNameForType_AllPrimitives()
        {
            NUnit.Framework.Assert.AreEqual("s32", ImHexPatternEntitySceneBinaryWriter.GetImHexPatternNameForType(typeof(int)));
            NUnit.Framework.Assert.AreEqual("float", ImHexPatternEntitySceneBinaryWriter.GetImHexPatternNameForType(typeof(float)));
            NUnit.Framework.Assert.AreEqual("u8", ImHexPatternEntitySceneBinaryWriter.GetImHexPatternNameForType(typeof(byte)));
            NUnit.Framework.Assert.AreEqual("bool", ImHexPatternEntitySceneBinaryWriter.GetImHexPatternNameForType(typeof(bool)));
            NUnit.Framework.Assert.AreEqual("double", ImHexPatternEntitySceneBinaryWriter.GetImHexPatternNameForType(typeof(double)));
            NUnit.Framework.Assert.AreEqual("u64", ImHexPatternEntitySceneBinaryWriter.GetImHexPatternNameForType(typeof(ulong)));
            NUnit.Framework.Assert.AreEqual("s64", ImHexPatternEntitySceneBinaryWriter.GetImHexPatternNameForType(typeof(long)));
            NUnit.Framework.Assert.AreEqual("s16", ImHexPatternEntitySceneBinaryWriter.GetImHexPatternNameForType(typeof(short)));
            NUnit.Framework.Assert.AreEqual("u16", ImHexPatternEntitySceneBinaryWriter.GetImHexPatternNameForType(typeof(ushort)));
            NUnit.Framework.Assert.AreEqual("u32", ImHexPatternEntitySceneBinaryWriter.GetImHexPatternNameForType(typeof(uint)));
            NUnit.Framework.Assert.AreEqual("s8", ImHexPatternEntitySceneBinaryWriter.GetImHexPatternNameForType(typeof(sbyte)));
            NUnit.Framework.Assert.AreEqual("char", ImHexPatternEntitySceneBinaryWriter.GetImHexPatternNameForType(typeof(char)));
        }

        [Test]
        public void GetImHexPatternNameForType_NonPrimitive()
        {
            NUnit.Framework.Assert.AreEqual("Unity_Entities_Tests_EcsTestData", ImHexPatternEntitySceneBinaryWriter.GetImHexPatternNameForType(typeof(EcsTestData)));
        }

        [Test]
        public void GetImHexPatternNameForType_Generic_Flattened()
        {
            var result = ImHexPatternEntitySceneBinaryWriter.GetImHexPatternNameForType(typeof(BlobAssetReference<int>));
            NUnit.Framework.Assert.That(result, Does.Not.Contain("<"));
        }

        [Test]
        public void GetWrittenTypeName_And_GetDispatchTypeName_AreConsistent()
        {
            var types = new[]
            {
                typeof(EcsTestData),
                typeof(BlobAssetReference<int>),
                typeof(BlobAssetReference<float>),
            };

            foreach (var type in types)
            {
                var writtenName = ImHexPatternEntitySceneBinaryWriter.GetWrittenTypeName(type);
                var dispatchName = ImHexPatternEntitySceneBinaryWriter.GetDispatchTypeName(type);
                NUnit.Framework.Assert.AreEqual(writtenName, dispatchName, $"Name mismatch for {type.FullName}");
            }
        }

        [Test]
        public void ReplaceMarkerSection_ReplacesContentBetweenMarkers()
        {
            var content = "before\n// BEGIN\nold content\n// END\nafter";
            var result = ImHexPatternEntitySceneBinaryWriter.ReplaceMarkerSection(content, "// BEGIN", "// END", "new content");
            NUnit.Framework.Assert.That(result, Does.Contain("new content"));
            NUnit.Framework.Assert.That(result, Does.Not.Contain("old content"));
            NUnit.Framework.Assert.That(result, Does.Contain("before"));
            NUnit.Framework.Assert.That(result, Does.Contain("after"));
        }

        [Test]
        public void ReplaceMarkerSection_MissingMarkers_ReturnsUnchanged()
        {
            var content = "no markers here";
            var result = ImHexPatternEntitySceneBinaryWriter.ReplaceMarkerSection(content, "// BEGIN", "// END", "replacement");
            NUnit.Framework.Assert.AreEqual(content, result);
        }

        [Test]
        public void ReplaceMarkerSection_PreservesMarkerLines()
        {
            var content = "// BEGIN\nold\n// END";
            var result = ImHexPatternEntitySceneBinaryWriter.ReplaceMarkerSection(content, "// BEGIN", "// END", "new");
            NUnit.Framework.Assert.That(result, Does.Contain("// BEGIN"));
            NUnit.Framework.Assert.That(result, Does.Contain("// END"));
        }

        [Test]
        public void IsFakeGeneric_ReturnsFalse_ForNonGenericTypes()
        {
            NUnit.Framework.Assert.IsFalse(TypeHelper.IsFakeGeneric(typeof(int)));
            NUnit.Framework.Assert.IsFalse(TypeHelper.IsFakeGeneric(typeof(EcsTestData)));
        }

        [Test]
        public void IsChunkComponent_ReturnsFalse_ForNonChunkTypes()
        {
            NUnit.Framework.Assert.IsFalse(TypeHelper.IsChunkComponent(typeof(int)));
            NUnit.Framework.Assert.IsFalse(TypeHelper.IsChunkComponent(typeof(EcsTestData)));
        }
    }
}
#endif
