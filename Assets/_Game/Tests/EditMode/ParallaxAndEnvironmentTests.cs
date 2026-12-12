using HillRacing.Configuration;
using HillRacing.Environment.Clouds;
using HillRacing.Environment.Decorations;
using HillRacing.Environment.Parallax;
using HillRacing.Environment.Vegetation;
using NUnit.Framework;
using UnityEngine;

namespace HillRacing.Tests.EditMode
{
    [TestFixture]
    public sealed class ParallaxAndEnvironmentTests
    {
        private EnvironmentConfig envConfig;

        [SetUp]
        public void SetUp()
        {
            envConfig = EnvironmentConfig.CreateRuntimeInstance();
        }

        [TearDown]
        public void TearDown()
        {
            if (envConfig != null)
            {
                Object.DestroyImmediate(envConfig);
                envConfig = null;
            }
        }

        [Test]
        public void DefaultEnvironmentConfig_IsValidWithMonotonicParallaxDepth()
        {
            Assert.IsTrue(envConfig.Validate(out string error), error);
            Assert.Less(envConfig.CloudHorizontalParallax, envConfig.DistantMountains.horizontalParallax);
            Assert.Less(envConfig.DistantMountains.horizontalParallax, envConfig.FarHills.horizontalParallax);
            Assert.Less(envConfig.FarHills.horizontalParallax, envConfig.NearHills.horizontalParallax);
            Assert.Less(envConfig.NearHills.horizontalParallax, envConfig.VegetationHorizontalParallax);
        }

        [Test]
        public void ZeroCloudEnvironments_LikeMoonAndCave_PassValidation()
        {
            EnvironmentConfig lunarCfg = EnvironmentConfig.CreateRuntimeInstance(id: "moon_test", name: "Moon");
            var field = typeof(EnvironmentConfig).GetField("cloudCount", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            field.SetValue(lunarCfg, 0);
            Assert.IsTrue(lunarCfg.Validate(out string error), error);
            Object.DestroyImmediate(lunarCfg);
        }

        [Test]
        public void InvertedParallaxHierarchyOrEmptyId_FailsValidation()
        {
            Object.DestroyImmediate(envConfig);
            envConfig = EnvironmentConfig.CreateRuntimeInstance(mountainsParallax: 0.50f, farHillsParallax: 0.20f);
            Assert.IsFalse(envConfig.Validate(out _));

            Object.DestroyImmediate(envConfig);
            envConfig = EnvironmentConfig.CreateRuntimeInstance(id: " ");
            Assert.IsFalse(envConfig.Validate(out _));
        }

        [Test]
        public void ParallaxPositionFormula_FollowsConsistentConventionWithoutDrift()
        {
            Vector2 refCam = new Vector2(0f, 0f);
            Vector2 movedCam = new Vector2(100f, 20f);

            // Factor 0.0 (Sky) -> follows camera 1:1 (appears stationary on screen)
            Vector3 skyPos = ParallaxLayer.ComputeLayerWorldPosition(movedCam, refCam, 0f, 0f, 0f, 10f);
            Assert.AreEqual(100f, skyPos.x, 0.001f);
            Assert.AreEqual(20f, skyPos.y, 0.001f);

            // Factor 1.0 (Playable terrain) -> stationary in world space
            Vector3 terrainPos = ParallaxLayer.ComputeLayerWorldPosition(movedCam, refCam, 1f, 1f, 0f, 0f);
            Assert.AreEqual(0f, terrainPos.x, 0.001f);
            Assert.AreEqual(0f, terrainPos.y, 0.001f);

            // Distant mountains (0.15) move closer to camera speed than Near hills (0.40) -> slower apparent scroll
            Vector3 mtnPos = ParallaxLayer.ComputeLayerWorldPosition(movedCam, refCam, 0.15f, 0.05f, -5f, 6f);
            Vector3 nearPos = ParallaxLayer.ComputeLayerWorldPosition(movedCam, refCam, 0.40f, 0.20f, -5f, 3f);
            Assert.AreEqual(85f, mtnPos.x, 0.001f);
            Assert.AreEqual(60f, nearPos.x, 0.001f);
            Assert.Greater(mtnPos.x, nearPos.x);

            // Returning camera to origin restores exact initial position with zero accumulated drift
            Vector3 returnedPos = ParallaxLayer.ComputeLayerWorldPosition(refCam, refCam, 0.40f, 0.20f, -5f, 3f);
            Assert.AreEqual(0f, returnedPos.x, 0.0001f);
            Assert.AreEqual(-5f, returnedPos.y, 0.0001f);
        }

        [Test]
        public void RequiredTileRange_CoversCompleteViewportAcrossAspectRatiosZoomAndNegativeX()
        {
            float tileW = 20.48f;
            float[] aspects = { 4f / 3f, 16f / 9f, 21f / 9f };
            float[] camPositions = { -250f, 0f, 1250f };
            float[] zooms = { 4.5f, 5.5f, 7.5f };

            foreach (float aspect in aspects)
            {
                foreach (float camX in camPositions)
                {
                    foreach (float zoom in zooms)
                    {
                        float halfW = zoom * aspect;
                        float layerOriginX = camX * 0.6f; // parallax 0.40
                        ParallaxLayer.ComputeRequiredTileRange(camX, layerOriginX, tileW, halfW, 2f, out int minIdx, out int maxIdx);

                        float coveredLeft = layerOriginX + (minIdx * tileW) - (tileW * 0.5f);
                        float coveredRight = layerOriginX + (maxIdx * tileW) + (tileW * 0.5f);

                        Assert.LessOrEqual(coveredLeft, camX - halfW, $"Left gap at camX={camX}, aspect={aspect}, zoom={zoom}");
                        Assert.GreaterOrEqual(coveredRight, camX + halfW, $"Right gap at camX={camX}, aspect={aspect}, zoom={zoom}");
                    }
                }
            }
        }

        [Test]
        public void CloudWrapAndDeterministicDecorationHelpers_AreStableAndBounded()
        {
            float wrappedPos = CloudController.WrapSymmetric(35f, 20f);
            float wrappedNeg = CloudController.WrapSymmetric(-35f, 20f);
            Assert.GreaterOrEqual(wrappedPos, -20f);
            Assert.LessOrEqual(wrappedPos, 20f);
            Assert.GreaterOrEqual(wrappedNeg, -20f);
            Assert.LessOrEqual(wrappedNeg, 20f);

            double h1 = VegetationController.DeterministicHash01(-12, 50501, 101);
            double h2 = VegetationController.DeterministicHash01(-12, 50501, 101);
            double hDiff = VegetationController.DeterministicHash01(-12, 99999, 101);
            Assert.AreEqual(h1, h2, 0.0000001);
            Assert.AreNotEqual(h1, hDiff);

            Assert.AreEqual(6, TerrainDecorationSpawner.ComputeDecorationSlotsForChunk(40f, 1.4f));
            Assert.AreEqual(0, TerrainDecorationSpawner.ComputeDecorationSlotsForChunk(40f, 0f));
        }
    }
}
