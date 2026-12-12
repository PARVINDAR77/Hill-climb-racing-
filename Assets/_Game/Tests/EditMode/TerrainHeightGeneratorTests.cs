using System;
using HillRacing.Configuration;
using HillRacing.Terrain.Generation;
using NUnit.Framework;
using UnityEngine;

namespace HillRacing.Tests.EditMode
{
    [TestFixture]
    public sealed class TerrainHeightGeneratorTests
    {
        private TerrainConfig config;

        [SetUp]
        public void SetUp()
        {
            config = TerrainConfig.CreateRuntimeInstance();
        }

        [TearDown]
        public void TearDown()
        {
            if (config != null)
            {
                UnityEngine.Object.DestroyImmediate(config);
                config = null;
            }
        }

        [Test]
        public void SameSeed_ProducesIdenticalDeterministicTerrain()
        {
            var genA = new TerrainHeightGenerator(config, 12345);
            var genB = new TerrainHeightGenerator(config, 12345);

            for (double x = -120.0; x <= 1200.0; x += 3.75)
            {
                Assert.AreEqual(genA.SampleHeight(x), genB.SampleHeight(x), 0.00001f, $"Mismatch at x={x}");
            }
        }

        [Test]
        public void DifferentSeeds_ProduceDifferentTerrainProfiles()
        {
            var genA = new TerrainHeightGenerator(config, 12345);
            var genB = new TerrainHeightGenerator(config, 98765);

            float maxDiff = 0f;
            for (double x = 45.0; x <= 500.0; x += 2.5)
            {
                maxDiff = Mathf.Max(maxDiff, Mathf.Abs(genA.SampleHeight(x) - genB.SampleHeight(x)));
            }

            Assert.Greater(maxDiff, 0.5f, "Different seeds should produce noticeably distinct hill silhouettes.");
        }

        [Test]
        public void ChunkIndexCalculation_HandlesPositiveZeroAndNegativeCoordinates()
        {
            var gen = new TerrainHeightGenerator(config, 12345);

            Assert.AreEqual(0, gen.GetChunkIndexAtX(0.0));
            Assert.AreEqual(0, gen.GetChunkIndexAtX(39.99));
            Assert.AreEqual(1, gen.GetChunkIndexAtX(40.0));
            Assert.AreEqual(-1, gen.GetChunkIndexAtX(-0.01));
            Assert.AreEqual(-1, gen.GetChunkIndexAtX(-40.0));
            Assert.AreEqual(-2, gen.GetChunkIndexAtX(-40.01));
        }

        [Test]
        public void SafeStartingTerrain_IsFlatAroundSpawnAndTransitionsSmoothly()
        {
            var gen = new TerrainHeightGenerator(config, 12345);

            // Flat safe zone inside [-18, +18]
            for (double x = -18.0; x <= 18.0; x += 0.5)
            {
                Assert.AreEqual(config.BaseHeight, gen.SampleHeight(x), 0.0005f, $"Safe start should be flat at x={x}");
                Assert.AreEqual(0f, gen.SampleSlope(x), 0.002f, $"Safe start slope should be ~0 at x={x}");
            }

            // Transition past safe start into hills remains gentle
            float maxTransitionSlopeDeg = 0f;
            for (double x = 18.0; x <= 45.0; x += 0.25)
            {
                float slopeDeg = Mathf.Abs(Mathf.Atan(gen.SampleSlope(x)) * Mathf.Rad2Deg);
                maxTransitionSlopeDeg = Mathf.Max(maxTransitionSlopeDeg, slopeDeg);
            }

            Assert.LessOrEqual(maxTransitionSlopeDeg, config.InitialMaxSlopeDegrees + 1.0f);
        }

        [Test]
        public void AdjacentChunks_ShareExactBoundaryHeightsSlopesAndGhostPoints()
        {
            var gen = new TerrainHeightGenerator(config, 12345);
            int pointCount = gen.StepsPerChunk + 1;
            var ptsA = new Vector2[pointCount];
            var ptsB = new Vector2[pointCount];

            int[] testIndices = { -5, -1, 0, 1, 10, 100 };
            foreach (int idx in testIndices)
            {
                gen.SampleChunkLocalPoints(idx, ptsA, out Vector2 _, out Vector2 adjEndA);
                gen.SampleChunkLocalPoints(idx + 1, ptsB, out Vector2 adjStartB, out Vector2 _);

                // Final point of chunk A must match initial point of chunk B bit-for-bit in Y
                Assert.AreEqual(ptsA[pointCount - 1].y, ptsB[0].y, 0.00001f, $"Height seam mismatch between chunks {idx} and {idx + 1}");

                // Ghost points must match neighbor interior points for exact EdgeCollider2D & grass tangent parity
                Assert.AreEqual(ptsA[pointCount - 2].y, adjStartB.y, 0.00001f, $"Adjacent start ghost Y mismatch at chunk {idx + 1}");
                Assert.AreEqual(ptsB[1].y, adjEndA.y, 0.00001f, $"Adjacent end ghost Y mismatch at chunk {idx}");

                // Local slopes approaching and leaving the boundary must be smooth
                float step = (float)gen.ExactSampleSpacing;
                float slopeLeft = (ptsA[pointCount - 1].y - ptsA[pointCount - 2].y) / step;
                float slopeRight = (ptsB[1].y - ptsB[0].y) / step;
                Assert.Less(Mathf.Abs(slopeRight - slopeLeft), 0.15f, $"Abrupt slope discontinuity across boundary {idx}->{idx + 1}");
            }
        }

        [Test]
        public void GenerationOrderIndependence_AndRegenerationConsistency()
        {
            var gen = new TerrainHeightGenerator(config, 424242);
            int pointCount = gen.StepsPerChunk + 1;

            // Sample chunk 12 first (out of order)
            var outOfOrder = new Vector2[pointCount];
            gen.SampleChunkLocalPoints(12, outOfOrder, out Vector2 adjStart1, out Vector2 adjEnd1);

            // Sample chunks 0..12 sequentially
            var temp = new Vector2[pointCount];
            for (int i = 0; i <= 12; i++)
            {
                gen.SampleChunkLocalPoints(i, temp, out _, out _);
            }

            // Re-sample chunk 12
            var regenerated = new Vector2[pointCount];
            gen.SampleChunkLocalPoints(12, regenerated, out Vector2 adjStart2, out Vector2 adjEnd2);

            for (int i = 0; i < pointCount; i++)
            {
                Assert.AreEqual(outOfOrder[i].x, regenerated[i].x, 0.00001f);
                Assert.AreEqual(outOfOrder[i].y, regenerated[i].y, 0.00001f);
            }

            Assert.AreEqual(adjStart1, adjStart2);
            Assert.AreEqual(adjEnd1, adjEnd2);
        }

        [Test]
        public void SlopeAndCurvatureConstraints_HoldAcrossLongDistance()
        {
            var gen = new TerrainHeightGenerator(config, 12345);
            double step = gen.ExactSampleSpacing;
            float maxObservedSlopeDeg = 0f;
            float maxObservedCurvature = 0f;

            // Scan 2000 meters across all difficulty tiers (Beginner -> Advanced)
            float prevY = gen.SampleHeight(-step);
            float currY = gen.SampleHeight(0.0);

            for (double x = step; x <= 2000.0; x += step)
            {
                float nextY = gen.SampleHeight(x);
                Assert.IsFalse(float.IsNaN(nextY) || float.IsInfinity(nextY));
                Assert.GreaterOrEqual(nextY, config.MinTerrainHeight - 0.01f);
                Assert.LessOrEqual(nextY, config.MaxTerrainHeight + 0.01f);

                float slope = (nextY - currY) / (float)step;
                float slopeDeg = Mathf.Abs(Mathf.Atan(slope) * Mathf.Rad2Deg);
                maxObservedSlopeDeg = Mathf.Max(maxObservedSlopeDeg, slopeDeg);

                float curvature = Mathf.Abs((nextY - (2f * currY) + prevY) / (float)(step * step));
                maxObservedCurvature = Mathf.Max(maxObservedCurvature, curvature);

                prevY = currY;
                currY = nextY;
            }

            Assert.LessOrEqual(maxObservedSlopeDeg, config.AdvancedMaxSlopeDegrees + 2.0f,
                $"Slope exceeded configured ceiling: {maxObservedSlopeDeg:F2} deg");
            Assert.LessOrEqual(maxObservedCurvature, config.MaxCurvature * 1.5f,
                $"Curvature exceeded vehicle-safe ceiling: {maxObservedCurvature:F3}");
        }

        [Test]
        public void DifficultyProgression_IncreasesSmoothlyAndPlateausWithinLimits()
        {
            var diffCtrl = new TerrainDifficultyController(config);

            TerrainDifficultySample d0 = diffCtrl.Evaluate(0.0);
            TerrainDifficultySample d200 = diffCtrl.Evaluate(200.0);
            TerrainDifficultySample d500 = diffCtrl.Evaluate(500.0);
            TerrainDifficultySample d1000 = diffCtrl.Evaluate(1000.0);
            TerrainDifficultySample d2000 = diffCtrl.Evaluate(2000.0);
            TerrainDifficultySample d10000 = diffCtrl.Evaluate(10000.0);

            Assert.AreEqual(TerrainDifficultyTier.Beginner, d0.Tier);
            Assert.AreEqual(TerrainDifficultyTier.Easy, d200.Tier);
            Assert.AreEqual(TerrainDifficultyTier.Medium, d500.Tier);
            Assert.AreEqual(TerrainDifficultyTier.Hard, d1000.Tier);
            Assert.AreEqual(TerrainDifficultyTier.Advanced, d2000.Tier);

            Assert.Less(d0.Difficulty01, d200.Difficulty01);
            Assert.Less(d200.Difficulty01, d500.Difficulty01);
            Assert.Less(d500.Difficulty01, d1000.Difficulty01);
            Assert.LessOrEqual(d1000.Difficulty01, d2000.Difficulty01);

            // Plateau: infinite distance does not push difficulty beyond 1.0 or exceed max slope
            Assert.AreEqual(1.0f, d2000.Difficulty01, 0.01f);
            Assert.AreEqual(d2000.Difficulty01, d10000.Difficulty01, 0.001f);
            Assert.LessOrEqual(d10000.MaxSlopeDegrees, config.AdvancedMaxSlopeDegrees + 0.01f);
        }

        [Test]
        public void TerrainSections_IntroduceVariedChallengesWithoutMonotonicRepeats()
        {
            var gen = new TerrainHeightGenerator(config, 12345);
            double segLen = config.MacroSegmentLength;
            var distinctTypes = new System.Collections.Generic.HashSet<TerrainSegmentType>();

            TerrainSegmentType prev = gen.EvaluateSegmentType(segLen * 0.5);
            distinctTypes.Add(prev);

            for (int seg = 1; seg <= 12; seg++)
            {
                double x = (seg + 0.5) * segLen;
                TerrainSegmentType curr = gen.EvaluateSegmentType(x);
                distinctTypes.Add(curr);
                if (curr != TerrainSegmentType.Recovery && prev != TerrainSegmentType.Recovery)
                {
                    Assert.AreNotEqual(prev, curr, $"Back-to-back duplicate terrain section at segment {seg}: {curr}");
                }

                prev = curr;
            }

            Assert.GreaterOrEqual(distinctTypes.Count, 5, "Expected at least 5 distinct Hill Climb Racing section types across opening 12 segments.");
        }
    }
}
