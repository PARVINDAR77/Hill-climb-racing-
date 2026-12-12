using System;
using HillRacing.Configuration;
using HillRacing.Terrain.Collision;
using HillRacing.Terrain.Generation;
using HillRacing.Terrain.Queries;
using HillRacing.Terrain.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace HillRacing.Tests.EditMode
{
    [TestFixture]
    public sealed class TerrainMeshAndColliderTests
    {
        private TerrainConfig config;
        private Mesh meshA;
        private Mesh meshB;

        [SetUp]
        public void SetUp()
        {
            config = TerrainConfig.CreateRuntimeInstance();
            meshA = new Mesh { name = "TestMeshA" };
            meshB = new Mesh { name = "TestMeshB" };
        }

        [TearDown]
        public void TearDown()
        {
            if (meshA != null) { UnityEngine.Object.DestroyImmediate(meshA); meshA = null; }
            if (meshB != null) { UnityEngine.Object.DestroyImmediate(meshB); meshB = null; }
            if (config != null) { UnityEngine.Object.DestroyImmediate(config); config = null; }
        }

        [Test]
        public void SoilMeshBuilder_ProducesValidTopologyWindingAndContinuousUVsAcrossChunks()
        {
            var gen = new TerrainHeightGenerator(config, 12345);
            int ptCount = gen.StepsPerChunk + 1;
            var ptsA = new Vector2[ptCount];
            var ptsB = new Vector2[ptCount];

            gen.SampleChunkLocalPoints(2, ptsA, out _, out _);
            gen.SampleChunkLocalPoints(3, ptsB, out _, out _);

            var bufA = new TerrainMeshBuffers();
            var bufB = new TerrainMeshBuffers();

            TerrainMeshBuilder.BuildSoilMesh(meshA, bufA, ptsA, ptCount, gen.GetChunkStartX(2), config.BaseHeight, config.GroundDepth, config.SoilTextureTiling);
            TerrainMeshBuilder.BuildSoilMesh(meshB, bufB, ptsB, ptCount, gen.GetChunkStartX(3), config.BaseHeight, config.GroundDepth, config.SoilTextureTiling);

            Vector3[] vertsA = meshA.vertices;
            int[] trisA = meshA.triangles;
            Vector2[] uvsA = meshA.uv;
            Vector2[] uvsB = meshB.uv;

            Assert.AreEqual(ptCount * 2, vertsA.Length);
            Assert.AreEqual((ptCount - 1) * 6, trisA.Length);
            Assert.AreEqual(vertsA.Length, uvsA.Length);

            // Validate every triangle has finite indices & front-facing CW winding (cross.z < 0 in Unity LH space)
            for (int t = 0; t < trisA.Length; t += 3)
            {
                Vector3 v0 = vertsA[trisA[t]];
                Vector3 v1 = vertsA[trisA[t + 1]];
                Vector3 v2 = vertsA[trisA[t + 2]];
                Vector3 cross = Vector3.Cross(v1 - v0, v2 - v0);
                Assert.Less(cross.z, 0f, $"Triangle {t / 3} has inverted winding (cross.z={cross.z}).");
            }

            // Shared boundary UV phase continuity modulo 1.0 (Repeat wrap)
            int lastTopIdx = (ptCount - 1) * 2;
            float fracA = uvsA[lastTopIdx].x - Mathf.Floor(uvsA[lastTopIdx].x);
            float fracB = uvsB[0].x - Mathf.Floor(uvsB[0].x);
            float phaseDiff = Mathf.Abs(fracA - fracB);
            if (phaseDiff > 0.5f) phaseDiff = 1f - phaseDiff;

            Assert.Less(phaseDiff, 0.001f, $"Soil U texture coordinate seam detected: A={uvsA[lastTopIdx].x}, B={uvsB[0].x}");
            Assert.AreEqual(uvsA[lastTopIdx].y, uvsB[0].y, 0.0005f, "Soil V texture coordinate must match across seam.");
        }

        [Test]
        public void GrassMeshBuilder_MaintainsSeamlessBoundaryVerticesAndClampedMiters()
        {
            var gen = new TerrainHeightGenerator(config, 54321);
            int ptCount = gen.StepsPerChunk + 1;
            var ptsA = new Vector2[ptCount];
            var ptsB = new Vector2[ptCount];

            gen.SampleChunkLocalPoints(4, ptsA, out Vector2 adjStartA, out Vector2 adjEndA);
            gen.SampleChunkLocalPoints(5, ptsB, out Vector2 adjStartB, out Vector2 adjEndB);

            var bufA = new TerrainMeshBuffers();
            var bufB = new TerrainMeshBuffers();

            GrassMeshBuilder.BuildGrassMesh(meshA, bufA, ptsA, ptCount, adjStartA, adjEndA, gen.GetChunkStartX(4), config.GrassThickness, config.GrassTopOffset, config.GrassTextureTilingX);
            GrassMeshBuilder.BuildGrassMesh(meshB, bufB, ptsB, ptCount, adjStartB, adjEndB, gen.GetChunkStartX(5), config.GrassThickness, config.GrassTopOffset, config.GrassTextureTilingX);

            Vector3[] vertsA = meshA.vertices;
            Vector3[] vertsB = meshB.vertices;
            int lastTop = (ptCount - 1) * 2;
            int lastBot = lastTop + 1;

            // Convert chunk-local X to global X and verify both TOP and BOTTOM grass strip edges meet cleanly
            double startXA = gen.GetChunkStartX(4);
            double startXB = gen.GetChunkStartX(5);

            Assert.AreEqual(startXA + vertsA[lastTop].x, startXB + vertsB[0].x, 0.001f, "Grass top X seam mismatch.");
            Assert.AreEqual(vertsA[lastTop].y, vertsB[0].y, 0.001f, "Grass top Y seam mismatch.");
            Assert.AreEqual(startXA + vertsA[lastBot].x, startXB + vertsB[1].x, 0.001f, "Grass bottom X seam mismatch.");
            Assert.AreEqual(vertsA[lastBot].y, vertsB[1].y, 0.001f, "Grass bottom Y seam mismatch.");

            // Verify sharp V-curve miter clamping does not blow up
            GrassMeshBuilder.ComputeClampedMiterNormal(
                new Vector2(-1f, 2f),
                new Vector2(0f, 0f),
                new Vector2(1f, 2f),
                out Vector2 miterN,
                out float miterScale);

            Assert.AreEqual(1f, miterN.magnitude, 0.001f);
            Assert.LessOrEqual(miterScale, 1.45f + 0.001f);
        }

        [Test]
        public void TerrainColliderBuilder_MatchesSurfaceExactlyAndPreservesSimplifiedEndpoints()
        {
            var gen = new TerrainHeightGenerator(config, 12345);
            int ptCount = gen.StepsPerChunk + 1;
            var pts = new Vector2[ptCount];
            gen.SampleChunkLocalPoints(1, pts, out _, out _);

            Vector2[] exact = TerrainColliderBuilder.BuildColliderPoints(pts, ptCount, simplificationTolerance: 0f);
            Assert.AreEqual(ptCount, exact.Length);
            Assert.AreEqual(pts[0], exact[0]);
            Assert.AreEqual(pts[ptCount - 1], exact[exact.Length - 1]);

            Vector2[] simplified = TerrainColliderBuilder.BuildColliderPoints(pts, ptCount, simplificationTolerance: 0.02f);
            Assert.GreaterOrEqual(simplified.Length, 2);
            Assert.LessOrEqual(simplified.Length, ptCount);
            Assert.AreEqual(pts[0], simplified[0], "Simplification must preserve start boundary point.");
            Assert.AreEqual(pts[ptCount - 1], simplified[simplified.Length - 1], "Simplification must preserve end boundary point.");
        }

        [Test]
        public void TerrainQueryService_ReturnsAccurateHeightsSlopesNormalsAndPlacementSuitability()
        {
            var gen = new TerrainHeightGenerator(config, 12345);
            var query = new TerrainQueryService(gen);

            // Safe flat starting area around x=0
            Assert.IsTrue(query.TryGetHeightAtX(0f, out float h0));
            Assert.AreEqual(config.BaseHeight, h0, 0.001f);
            Assert.IsTrue(query.TryGetSlopeAtX(0f, out float s0));
            Assert.AreEqual(0f, s0, 0.002f);
            Assert.IsTrue(query.TryGetSurfaceNormalAtX(0f, out Vector2 n0));
            Assert.AreEqual(0f, n0.x, 0.01f);
            Assert.AreEqual(1f, n0.y, 0.01f);
            Assert.IsTrue(query.IsSlopeSuitableForPlacement(0f, maxSlopeDegrees: 10f));

            // Active-only query returns false when no chunk dictionary is loaded
            Assert.IsFalse(query.IsTerrainReadyAtX(0f));
            Assert.IsFalse(query.TryGetHeightAtX(0f, out _, allowUnloadedFallback: false));

            // Interpolated fallback height at sample grid points matches generator height exactly
            double sampleX = 123.5; // Exact multiple of 0.25
            Assert.IsTrue(query.TryGetHeightAtX((float)sampleX, out float queriedH));
            Assert.AreEqual(gen.SampleHeight(sampleX), queriedH, 0.0005f);

            // Surface normal always points upward with unit length
            Assert.IsTrue(query.TryGetSurfaceNormalAtX(247.3f, out Vector2 nHill));
            Assert.AreEqual(1f, nHill.magnitude, 0.001f);
            Assert.Greater(nHill.y, 0.5f);
        }
    }
}
