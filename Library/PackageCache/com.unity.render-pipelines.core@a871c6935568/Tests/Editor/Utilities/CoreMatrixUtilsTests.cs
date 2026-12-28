using NUnit.Framework;

namespace UnityEngine.Rendering.Tests
{
    class CoreMatrixUtilsTests
    {
        const float k_Tolerance = 1e-4f;

        static readonly Matrix4x4 k_Perspective = Matrix4x4.Perspective(60f, 1.5f, 0.3f, 1000f);
        static readonly Matrix4x4 k_CenteredOrtho = Matrix4x4.Ortho(-2f, 2f, -1f, 1f, 0.1f, 100f);
        static readonly Matrix4x4 k_OffCenterOrtho = Matrix4x4.Ortho(-1f, 3f, -0.5f, 2f, 0.1f, 100f);

        static readonly Matrix4x4 k_View = Matrix4x4.TRS(new Vector3(1f, 2f, 3f), Quaternion.Euler(10f, 20f, 30f), Vector3.one).inverse;

        static readonly TestCaseData[] k_RightHandSides =
        {
            new TestCaseData(Matrix4x4.identity).SetName("{m}(Identity)"),
            new TestCaseData(k_View).SetName("{m}(View)"),
            new TestCaseData(Matrix4x4.TRS(new Vector3(-4f, 0.5f, 7f), Quaternion.Euler(-45f, 90f, 5f), new Vector3(1f, 2f, 0.5f))).SetName("{m}(ScaledTRS)"),
        };

        static void AssertMatricesEqual(Matrix4x4 expected, Matrix4x4 actual)
        {
            for (int row = 0; row < 4; ++row)
            {
                for (int column = 0; column < 4; ++column)
                    Assert.AreEqual(expected[row, column], actual[row, column], k_Tolerance, $"Mismatch at m{row}{column}");
            }
        }

        static void AssertFrustumPlanesEqual(Matrix4x4 expected, Matrix4x4 actual)
        {
            var expectedPlanes = GeometryUtility.CalculateFrustumPlanes(expected);
            var actualPlanes = GeometryUtility.CalculateFrustumPlanes(actual);
            for (int i = 0; i < expectedPlanes.Length; ++i)
            {
                Assert.AreEqual(0f, (expectedPlanes[i].normal - actualPlanes[i].normal).magnitude, k_Tolerance, $"Normal mismatch for plane {i}");
                Assert.AreEqual(expectedPlanes[i].distance, actualPlanes[i].distance, k_Tolerance, $"Distance mismatch for plane {i}");
            }
        }

        [TestCaseSource(nameof(k_RightHandSides))]
        public void MultiplyPerspectiveMatrix_EqualsFullMultiplication(Matrix4x4 rhs)
        {
            AssertMatricesEqual(k_Perspective * rhs, CoreMatrixUtils.MultiplyPerspectiveMatrix(k_Perspective, rhs));
        }

        [TestCaseSource(nameof(k_RightHandSides))]
        public void MultiplyProjectionMatrix_Perspective_EqualsFullMultiplication(Matrix4x4 rhs)
        {
            AssertMatricesEqual(k_Perspective * rhs, CoreMatrixUtils.MultiplyProjectionMatrix(k_Perspective, rhs, false));
        }

        [TestCaseSource(nameof(k_RightHandSides))]
        public void MultiplyProjectionMatrix_CenteredOrtho_EqualsFullMultiplication(Matrix4x4 rhs)
        {
            AssertMatricesEqual(k_CenteredOrtho * rhs, CoreMatrixUtils.MultiplyProjectionMatrix(k_CenteredOrtho, rhs, true));
        }

        [Test]
        public void MultiplyProjectionMatrix_CenteredGPUOrtho_EqualsFullMultiplication([Values(false, true)] bool renderIntoTexture)
        {
            var gpuOrtho = GL.GetGPUProjectionMatrix(k_CenteredOrtho, renderIntoTexture);
            AssertMatricesEqual(gpuOrtho * k_View, CoreMatrixUtils.MultiplyProjectionMatrix(gpuOrtho, k_View, true));
        }

        [Test]
        public void MultiplyProjectionMatrix_CenteredOrtho_ProducesSameFrustumPlanesAsFullMultiplication()
        {
            AssertFrustumPlanesEqual(k_CenteredOrtho * k_View, CoreMatrixUtils.MultiplyProjectionMatrix(k_CenteredOrtho, k_View, true));
        }

        [TestCaseSource(nameof(k_RightHandSides))]
        public void MultiplyOrthoMatrix_CenteredOrtho_EqualsFullMultiplication(Matrix4x4 rhs)
        {
            AssertMatricesEqual(k_CenteredOrtho * rhs, CoreMatrixUtils.MultiplyOrthoMatrix(k_CenteredOrtho, rhs, true));
        }

        [TestCaseSource(nameof(k_RightHandSides))]
        public void MultiplyOrthoMatrix_OffCenterOrtho_EqualsFullMultiplication(Matrix4x4 rhs)
        {
            AssertMatricesEqual(k_OffCenterOrtho * rhs, CoreMatrixUtils.MultiplyOrthoMatrix(k_OffCenterOrtho, rhs, false));
        }

        static readonly Vector3[] k_Translations =
        {
            Vector3.zero,
            new Vector3(1f, -2f, 3f),
            new Vector3(-10.5f, 0.25f, 100f),
        };

        static readonly TestCaseData[] k_TranslatedMatrices =
        {
            new TestCaseData(Matrix4x4.identity).SetName("{m}(Identity)"),
            new TestCaseData(k_View).SetName("{m}(View)"),
            new TestCaseData(Matrix4x4.TRS(new Vector3(-4f, 0.5f, 7f), Quaternion.Euler(-45f, 90f, 5f), new Vector3(1f, 2f, 0.5f))).SetName("{m}(ScaledTRS)"),
            new TestCaseData(k_Perspective).SetName("{m}(Perspective)"),
            new TestCaseData(k_Perspective * k_View).SetName("{m}(PerspectiveViewProjection)"),
        };

        [TestCaseSource(nameof(k_RightHandSides))]
        public void MatrixTimesTranslation_AffineMatrix_EqualsFullMultiplication(Matrix4x4 matrix)
        {
            foreach (var translation in k_Translations)
            {
                var actual = matrix;
                CoreMatrixUtils.MatrixTimesTranslation(ref actual, translation);

                AssertMatricesEqual(matrix * Matrix4x4.Translate(translation), actual);
            }
        }

        [TestCaseSource(nameof(k_TranslatedMatrices))]
        public void TranslationTimesMatrix_EqualsFullMultiplication(Matrix4x4 matrix)
        {
            foreach (var translation in k_Translations)
            {
                var actual = matrix;
                CoreMatrixUtils.TranslationTimesMatrix(ref actual, translation);

                AssertMatricesEqual(Matrix4x4.Translate(translation) * matrix, actual);
            }
        }

        static readonly TestCaseData[] k_CameraTransforms =
        {
            new TestCaseData(Vector3.zero, Quaternion.identity).SetName("{m}(Origin)"),
            new TestCaseData(new Vector3(1f, 2f, 3f), Quaternion.Euler(10f, 20f, 30f)).SetName("{m}(Rotated)"),
            new TestCaseData(new Vector3(-500f, 20f, 1234.5f), Quaternion.Euler(-80f, 170f, -5f)).SetName("{m}(FarFromOrigin)"),
        };

        [TestCaseSource(nameof(k_CameraTransforms))]
        public void GetWorldPositionFromOrthonormalViewMatrix_ReturnsCameraPosition(Vector3 position, Quaternion rotation)
        {
            var cameraToWorld = Matrix4x4.TRS(position, rotation, Vector3.one);
            var view = Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * cameraToWorld.inverse;

            var actual = CoreMatrixUtils.GetWorldPositionFromOrthonormalViewMatrix(view);

            Assert.AreEqual(0f, (position - actual).magnitude, 1e-3f);
        }

        [TestCaseSource(nameof(k_CameraTransforms))]
        public void GetWorldPositionFromOrthonormalViewMatrix_MatchesInverseViewMatrix(Vector3 position, Quaternion rotation)
        {
            var view = Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * Matrix4x4.TRS(position, rotation, Vector3.one).inverse;
            Vector3 expected = view.inverse.GetColumn(3);

            var actual = CoreMatrixUtils.GetWorldPositionFromOrthonormalViewMatrix(view);

            Assert.AreEqual(0f, (expected - actual).magnitude, 1e-3f);
        }
    }
}
