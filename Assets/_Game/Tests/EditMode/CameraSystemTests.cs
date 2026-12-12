using HillRacing.Camera;
using HillRacing.Configuration;
using HillRacing.Terrain.Generation;
using HillRacing.Terrain.Queries;
using NUnit.Framework;
using UnityEngine;

namespace HillRacing.Tests.EditMode
{
    [TestFixture]
    public sealed class CameraSystemTests
    {
        private CameraConfig config;
        private TerrainConfig terrainConfig;

        [SetUp]
        public void SetUp()
        {
            config = CameraConfig.CreateRuntimeInstance();
        }

        [TearDown]
        public void TearDown()
        {
            if (config != null) { Object.DestroyImmediate(config); config = null; }
            if (terrainConfig != null) { Object.DestroyImmediate(terrainConfig); terrainConfig = null; }
        }

        [Test]
        public void DefaultCameraConfig_IsValidAndMatchesInitialBaseline()
        {
            Assert.IsTrue(config.Validate(out string error), error);
            Assert.AreEqual(5.5f, config.DefaultOrthographicSize, 0.001f);
            Assert.AreEqual(4.5f, config.MinOrthographicSize, 0.001f);
            Assert.AreEqual(7.5f, config.MaxOrthographicSize, 0.001f);
            Assert.AreEqual(-10f, config.CameraZ, 0.001f);
            Assert.AreEqual(0.32f, config.ForwardViewportX, 0.001f);
            Assert.AreEqual(0.45f, config.VehicleViewportY, 0.001f);
        }

        [Test]
        public void InvalidZoomOrLookAheadConfig_FailsValidation()
        {
            Object.DestroyImmediate(config);
            config = CameraConfig.CreateRuntimeInstance(defaultSize: 8.5f, minSize: 4.5f, maxSize: 7.5f);
            Assert.IsFalse(config.Validate(out _));

            Object.DestroyImmediate(config);
            config = CameraConfig.CreateRuntimeInstance(baseLookAhead: 6f, maxLookAhead: 4f);
            Assert.IsFalse(config.Validate(out _));

            Object.DestroyImmediate(config);
            config = CameraConfig.CreateRuntimeInstance(forwardViewportX: 0.99f);
            Assert.IsFalse(config.Validate(out _));
        }

        [Test]
        public void CameraLookAhead_ShiftsForwardAndTransitionsSmoothlyOnReverseWithoutFlicker()
        {
            var lookAhead = new CameraLookAhead();
            lookAhead.Reset(config);

            // Sustained forward speed produces positive look-ahead
            float forwardOffset = 0f;
            for (int i = 0; i < 60; i++)
            {
                forwardOffset = lookAhead.Step(config, horizontalVelocity: 10f, orthographicSize: 5.5f, aspectRatio: 16f / 9f, deltaTime: 0.02f);
            }

            Assert.AreEqual(CameraTravelDirection.Forward, lookAhead.TravelDirection);
            Assert.Greater(lookAhead.CurrentLookAheadOffset, 2.5f);
            Assert.Greater(forwardOffset, 3.0f);

            // Tiny negative speed inside hysteresis band must NOT flicker immediately into Reverse
            lookAhead.Step(config, horizontalVelocity: -0.4f, orthographicSize: 5.5f, aspectRatio: 16f / 9f, deltaTime: 0.02f);
            Assert.AreEqual(CameraTravelDirection.Forward, lookAhead.TravelDirection);

            // Sustained reverse speed smoothly transitions to negative look-ahead
            float reverseOffset = 0f;
            for (int i = 0; i < 120; i++)
            {
                reverseOffset = lookAhead.Step(config, horizontalVelocity: -5f, orthographicSize: 5.5f, aspectRatio: 16f / 9f, deltaTime: 0.02f);
            }

            Assert.AreEqual(CameraTravelDirection.Reverse, lookAhead.TravelDirection);
            Assert.Less(lookAhead.CurrentLookAheadOffset, -1.0f);
            Assert.Less(reverseOffset, -1.0f);
        }

        [Test]
        public void ViewportComposition_KeepsVehicleSafelyFramedAcrossAspectRatios()
        {
            float[] aspects = { 4f / 3f, 16f / 9f, 19.5f / 9f, 21f / 9f };
            foreach (float aspect in aspects)
            {
                float ortho = 5.5f;
                float viewW = 2f * ortho * aspect;
                float offset = CameraLookAhead.ComputeTotalHorizontalOffset(5.0f, 0.32f, ortho, aspect);
                float resultingVehicleViewportX = 0.5f - (offset / viewW);

                Assert.GreaterOrEqual(resultingVehicleViewportX, 0.17f, $"Vehicle pushed too far left on aspect {aspect:F2}");
                Assert.LessOrEqual(resultingVehicleViewportX, 0.50f, $"Forward vehicle should remain left of center on aspect {aspect:F2}");
            }
        }

        [Test]
        public void CameraZoomController_RespondsToSpeedAndSustainedAirborneWithinBounds()
        {
            var zoom = new CameraZoomController(config.DefaultOrthographicSize);
            zoom.Reset(config);

            // Brief suspension hop (0.10s < 0.22s threshold) must NOT trigger airborne tracking
            for (int i = 0; i < 5; i++)
            {
                zoom.Step(config, vehicleSpeedMagnitude: 4f, isRawAirborne: true, heightAboveGround: 0.4f, terrainVariationHint01: 0f, deltaTime: 0.02f);
            }

            Assert.IsFalse(zoom.IsSustainedAirborne, "Brief bump hop should not trigger airborne zoom.");

            // Sustained high speed + jump smoothly zooms out but stays <= MaxOrthographicSize
            float peakSize = config.DefaultOrthographicSize;
            for (int i = 0; i < 120; i++)
            {
                peakSize = zoom.Step(config, vehicleSpeedMagnitude: 15f, isRawAirborne: true, heightAboveGround: 4f, terrainVariationHint01: 0.8f, deltaTime: 0.02f);
                Assert.GreaterOrEqual(peakSize, config.MinOrthographicSize);
                Assert.LessOrEqual(peakSize, config.MaxOrthographicSize);
            }

            Assert.IsTrue(zoom.IsSustainedAirborne);
            Assert.Greater(peakSize, config.DefaultOrthographicSize + 0.8f);

            // Landing smoothly recovers back toward default size
            float landedSize = peakSize;
            for (int i = 0; i < 160; i++)
            {
                landedSize = zoom.Step(config, vehicleSpeedMagnitude: 0f, isRawAirborne: false, heightAboveGround: 0f, terrainVariationHint01: 0f, deltaTime: 0.02f);
            }

            Assert.IsFalse(zoom.IsSustainedAirborne);
            Assert.Less(landedSize, peakSize - 0.5f);
            Assert.AreEqual(config.DefaultOrthographicSize, landedSize, 0.2f);
        }

        [Test]
        public void SoftDeadZone_SuppressesSmallJitterAndTracksOutsideBoundary()
        {
            float inside = GameplayCameraController.ApplySoftDeadZone(currentAnchor: 10f, targetValue: 10.2f, halfDeadZone: 0.35f, maxError: 3.5f);
            Assert.AreEqual(10f, inside, 0.0001f);

            float outside = GameplayCameraController.ApplySoftDeadZone(currentAnchor: 10f, targetValue: 11.0f, halfDeadZone: 0.35f, maxError: 3.5f);
            Assert.AreEqual(10.65f, outside, 0.0001f);
        }

        [Test]
        public void TerrainAwareCamera_ComputesSafeBiasAndHandlesNullQuery()
        {
            var terrainAware = new TerrainAwareCamera();
            TerrainFramingHint none = terrainAware.Evaluate(null, config, Vector2.zero, 1f, false);
            Assert.IsFalse(none.HasTerrainData);
            Assert.AreEqual(0f, none.VerticalFramingBias);

            terrainConfig = TerrainConfig.CreateRuntimeInstance();
            var gen = new TerrainHeightGenerator(terrainConfig, 12345);
            var query = new TerrainQueryService(gen);

            // Flat safe start at x=0 has ~0 terrain bias
            TerrainFramingHint flat = terrainAware.Evaluate(query, config, new Vector2(0f, 1.0f), 1f, false);
            Assert.IsTrue(flat.HasTerrainData);
            Assert.AreEqual(0f, flat.VerticalFramingBias, 0.05f);

            // High airborne jump biases framing downward toward likely landing terrain
            TerrainFramingHint air = terrainAware.Evaluate(query, config, new Vector2(0f, 6.0f), 1f, isSustainedAirborne: true);
            Assert.IsTrue(air.HasTerrainData);
            Assert.Less(air.VerticalFramingBias, -0.5f);
        }
    }
}
