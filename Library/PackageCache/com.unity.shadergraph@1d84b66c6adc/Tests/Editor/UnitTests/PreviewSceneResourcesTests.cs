using System.Collections;
using NUnit.Framework;
using UnityEditor.ShaderGraph.Drawing;
using UnityEngine;
using UnityEngine.TestTools;

namespace UnityEditor.ShaderGraph.UnitTests
{
    class PreviewSceneResourcesTests
    {
        bool m_PreviousOptionsEnabled;
        EnterPlayModeOptions m_PreviousOptions;

        [SetUp]
        public void SetUp()
        {
            m_PreviousOptionsEnabled = EditorSettings.enterPlayModeOptionsEnabled;
            m_PreviousOptions = EditorSettings.enterPlayModeOptions;

            // The local PreviewSceneResources and this coroutine must survive entering Play mode
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
        }

        [TearDown]
        public void TearDown()
        {
            EditorSettings.enterPlayModeOptionsEnabled = m_PreviousOptionsEnabled;
            EditorSettings.enterPlayModeOptions = m_PreviousOptions;
        }

        // UUM-163950: the UITK preview quad was destroyed on entering Play mode, so UITK node previews stopped rendering
        [UnityTest]
        public IEnumerator PreviewMeshes_SurviveEnteringAndExitingPlayMode()
        {
            var resources = new PreviewSceneResources();
            bool uitkQuadAliveInPlayMode, quadAliveInPlayMode, sphereAliveInPlayMode;
            bool uitkQuadAliveAfterPlayMode;
            try
            {
                Assume.That(resources.uitk_quad != null, "UITK preview quad mesh missing before Play mode");

                yield return new EnterPlayMode();
                uitkQuadAliveInPlayMode = resources.uitk_quad != null;
                quadAliveInPlayMode = resources.quad != null;
                sphereAliveInPlayMode = resources.sphere != null;

                yield return new ExitPlayMode();
                uitkQuadAliveAfterPlayMode = resources.uitk_quad != null;
            }
            finally
            {
                resources.Dispose();
            }

            Assert.That(uitkQuadAliveInPlayMode, "UITK preview quad mesh was destroyed when entering Play mode");
            Assert.That(uitkQuadAliveAfterPlayMode, "UITK preview quad mesh was destroyed after exiting Play mode");
            Assert.That(quadAliveInPlayMode, "Preview quad mesh was destroyed when entering Play mode");
            Assert.That(sphereAliveInPlayMode, "Preview sphere mesh was destroyed when entering Play mode");
        }

        // The UITK quad is HideAndDontSave, so it leaks across domain reloads unless Dispose destroys it
        [Test]
        public void Dispose_DestroysOnlyItsOwnUITKQuadMesh()
        {
            var first = new PreviewSceneResources();
            var second = new PreviewSceneResources();
            Mesh firstQuad = first.uitk_quad;
            Mesh secondQuad = second.uitk_quad;
            try
            {
                Assume.That(firstQuad != null && secondQuad != null, "UITK preview quad mesh missing after creation");
                Assert.That(firstQuad, Is.Not.SameAs(secondQuad), "Preview resources share one UITK quad mesh");

                first.Dispose();

                Assert.That(firstQuad == null, "Dispose did not destroy the UITK preview quad mesh");
                Assert.That(secondQuad != null, "Dispose destroyed the UITK preview quad mesh of other preview resources");
            }
            finally
            {
                second.Dispose();
            }
        }
    }
}
