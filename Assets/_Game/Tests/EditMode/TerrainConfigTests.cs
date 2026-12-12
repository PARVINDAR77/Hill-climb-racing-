using HillRacing.Configuration;
using NUnit.Framework;
using UnityEngine;

namespace HillRacing.Tests.EditMode
{
    [TestFixture]
    public sealed class TerrainConfigTests
    {
        private TerrainConfig config;

        [TearDown]
        public void TearDown()
        {
            if (config != null)
            {
                Object.DestroyImmediate(config);
                config = null;
            }
        }

        [Test]
        public void DefaultRuntimeInstance_IsValidAndMatchesBaseline()
        {
            config = TerrainConfig.CreateRuntimeInstance();

            bool isValid = config.Validate(out string error);

            Assert.IsTrue(isValid, error);
            Assert.IsEmpty(error);
            Assert.AreEqual(40f, config.ChunkLength, 0.001f);
            Assert.AreEqual(0.25f, config.SampleSpacing, 0.001f);
            Assert.AreEqual(160, config.StepsPerChunk);
            Assert.AreEqual(12345, config.DefaultWorldSeed);
        }

        [Test]
        public void EmptyIdOrDisplayName_FailsValidation()
        {
            config = TerrainConfig.CreateRuntimeInstance(id: " ");
            Assert.IsFalse(config.Validate(out _));

            Object.DestroyImmediate(config);
            config = TerrainConfig.CreateRuntimeInstance(name: "");
            Assert.IsFalse(config.Validate(out _));
        }

        [Test]
        public void InvalidChunkLengthOrNonDivisibleSampleSpacing_FailsValidation()
        {
            config = TerrainConfig.CreateRuntimeInstance(chunkLen: 4f);
            Assert.IsFalse(config.Validate(out _));

            Object.DestroyImmediate(config);
            config = TerrainConfig.CreateRuntimeInstance(chunkLen: 40f, spacing: 0.37f);
            Assert.IsFalse(config.Validate(out _));
        }

        [Test]
        public void InvalidSlopeOrCurvatureConstraints_FailValidation()
        {
            config = TerrainConfig.CreateRuntimeInstance(initialSlopeDeg: 35f, advancedSlopeDeg: 20f);
            Assert.IsFalse(config.Validate(out _));

            Object.DestroyImmediate(config);
            config = TerrainConfig.CreateRuntimeInstance(advancedSlopeDeg: 75f);
            Assert.IsFalse(config.Validate(out _));

            Object.DestroyImmediate(config);
            config = TerrainConfig.CreateRuntimeInstance(curvature: 0f);
            Assert.IsFalse(config.Validate(out _));
        }

        [Test]
        public void InvalidAmplitudeOrWavelengthRanges_FailValidation()
        {
            config = TerrainConfig.CreateRuntimeInstance(initialAmp: 6f, maxAmp: 3f);
            Assert.IsFalse(config.Validate(out _));

            Object.DestroyImmediate(config);
            config = TerrainConfig.CreateRuntimeInstance(initialWave: 10f, minWave: 16f);
            Assert.IsFalse(config.Validate(out _));
        }

        [Test]
        public void MaxPooledChunksBelowActiveWindow_FailsValidation()
        {
            // Active window = 5 ahead + 2 behind + 1 current = 8; maxPool = 5 must fail
            config = TerrainConfig.CreateRuntimeInstance(chunksAhead: 5, chunksBehind: 2, prewarm: 4, maxPool: 5);
            Assert.IsFalse(config.Validate(out _));
        }
    }
}
