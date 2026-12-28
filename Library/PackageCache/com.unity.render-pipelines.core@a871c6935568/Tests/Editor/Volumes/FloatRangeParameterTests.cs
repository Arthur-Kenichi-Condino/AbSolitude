using NUnit.Framework;

namespace UnityEngine.Rendering.Tests
{
    class FloatRangeParameterTests
    {
        static readonly TestCaseData[] s_ClampCases =
        {
            new TestCaseData(new Vector2(1.5f, 2f), new Vector2(1f, 1f)),
            new TestCaseData(new Vector2(-1f, -0.5f), new Vector2(0f, 0f)),
            new TestCaseData(new Vector2(-1f, 2f), new Vector2(0f, 1f)),
            new TestCaseData(new Vector2(0.3f, 0.6f), new Vector2(0.3f, 0.6f)),
        };

        [TestCaseSource(nameof(s_ClampCases))]
        public void FloatRangeParameter_SetValue_ClampsBothEndsToLimits(Vector2 input, Vector2 expected)
        {
            var parameter = new FloatRangeParameter(new Vector2(0.2f, 0.8f), 0f, 1f);

            parameter.value = input;

            Assert.AreEqual(expected, parameter.value);
        }

        [TestCaseSource(nameof(s_ClampCases))]
        public void NoInterpFloatRangeParameter_SetValue_ClampsBothEndsToLimits(Vector2 input, Vector2 expected)
        {
            var parameter = new NoInterpFloatRangeParameter(new Vector2(0.2f, 0.8f), 0f, 1f);

            parameter.value = input;

            Assert.AreEqual(expected, parameter.value);
        }
    }
}
