using System;
using System.Collections.Generic;
using HillRacing.Terrain.Generation;
using HillRacing.Terrain.Streaming;
using UnityEngine;

namespace HillRacing.Terrain.Queries
{
    /// <summary>
    /// Authoritative terrain query implementation.
    /// Prefers active chunk line-segment interpolation (exact 1:1 match with rendered surface
    /// and EdgeCollider2D) and optionally falls back to deterministic TerrainHeightGenerator
    /// line-segment sampling for unloaded logical world coordinates.
    /// </summary>
    public sealed class TerrainQueryService : ITerrainQueryService
    {
        private TerrainHeightGenerator heightGenerator;
        private IReadOnlyDictionary<int, TerrainChunk> activeChunks;
        private double worldOriginOffsetX;

        public TerrainQueryService(
            TerrainHeightGenerator generator,
            IReadOnlyDictionary<int, TerrainChunk> loadedChunks = null)
        {
            Bind(generator, loadedChunks);
        }

        public void Bind(
            TerrainHeightGenerator generator,
            IReadOnlyDictionary<int, TerrainChunk> loadedChunks,
            double originOffsetX = 0.0)
        {
            heightGenerator = generator;
            activeChunks = loadedChunks;
            worldOriginOffsetX = originOffsetX;
        }

        public float ToLogicalWorldX(float unityLocalX)
        {
            return (float)(unityLocalX + worldOriginOffsetX);
        }

        public float ToUnityLocalX(float logicalWorldX)
        {
            return (float)(logicalWorldX - worldOriginOffsetX);
        }

        public int GetChunkIndexAtX(float worldX)
        {
            if (heightGenerator == null)
            {
                return 0;
            }

            return heightGenerator.GetChunkIndexAtX(worldX);
        }

        public bool IsTerrainReadyAtX(float worldX)
        {
            if (heightGenerator == null || activeChunks == null)
            {
                return false;
            }

            int chunkIndex = heightGenerator.GetChunkIndexAtX(worldX);
            return activeChunks.TryGetValue(chunkIndex, out TerrainChunk chunk) && chunk != null && chunk.IsActiveChunk;
        }

        public bool TryGetHeightAtX(float worldX, out float height, bool allowUnloadedFallback = true)
        {
            if (TryGetSurfaceSampleAtX(worldX, out TerrainSurfaceSample sample, allowUnloadedFallback))
            {
                height = sample.Height;
                return true;
            }

            height = 0f;
            return false;
        }

        public bool TryGetSurfaceNormalAtX(float worldX, out Vector2 normal, bool allowUnloadedFallback = true)
        {
            if (TryGetSurfaceSampleAtX(worldX, out TerrainSurfaceSample sample, allowUnloadedFallback))
            {
                normal = sample.Normal;
                return true;
            }

            normal = Vector2.up;
            return false;
        }

        public bool TryGetSlopeAtX(float worldX, out float slope, bool allowUnloadedFallback = true)
        {
            if (TryGetSurfaceSampleAtX(worldX, out TerrainSurfaceSample sample, allowUnloadedFallback))
            {
                slope = sample.Slope;
                return true;
            }

            slope = 0f;
            return false;
        }

        public bool TryGetSurfaceSampleAtX(float worldX, out TerrainSurfaceSample sample, bool allowUnloadedFallback = true)
        {
            if (heightGenerator == null || float.IsNaN(worldX) || float.IsInfinity(worldX))
            {
                sample = TerrainSurfaceSample.Invalid;
                return false;
            }

            int chunkIndex = heightGenerator.GetChunkIndexAtX(worldX);

            // 1. Prefer exact interpolated line segment from active chunk (matches EdgeCollider2D 1:1).
            if (activeChunks != null &&
                activeChunks.TryGetValue(chunkIndex, out TerrainChunk chunk) &&
                chunk != null &&
                chunk.IsActiveChunk &&
                chunk.TrySampleSurface(worldX, out float activeHeight, out float activeSlope, out Vector2 activeNormal))
            {
                sample = new TerrainSurfaceSample(
                    isValid: true,
                    fromActiveChunk: true,
                    chunkIndex: chunkIndex,
                    worldX: worldX,
                    height: activeHeight,
                    slope: activeSlope,
                    normal: activeNormal);
                return true;
            }

            if (!allowUnloadedFallback)
            {
                sample = TerrainSurfaceSample.Invalid;
                return false;
            }

            // 2. Deterministic fallback using the exact same sample grid spacing as generated chunks.
            double exactStep = heightGenerator.ExactSampleSpacing;
            long sampleIdx = (long)Math.Floor(worldX / exactStep);
            double x0 = sampleIdx * exactStep;
            double x1 = (sampleIdx + 1L) * exactStep;
            float y0 = heightGenerator.SampleHeight(x0);
            float y1 = heightGenerator.SampleHeight(x1);
            float t = Mathf.Clamp01((float)((worldX - x0) / exactStep));
            float height = Mathf.Lerp(y0, y1, t);
            float slope = (float)((y1 - y0) / exactStep);
            Vector2 normal = new Vector2(-slope, 1f).normalized;

            sample = new TerrainSurfaceSample(
                isValid: true,
                fromActiveChunk: false,
                chunkIndex: chunkIndex,
                worldX: worldX,
                height: height,
                slope: slope,
                normal: normal);
            return true;
        }

        public Vector2 GetSurfacePosition(float worldX, float verticalOffset = 0f, bool allowUnloadedFallback = true)
        {
            if (TryGetSurfaceSampleAtX(worldX, out TerrainSurfaceSample sample, allowUnloadedFallback))
            {
                return new Vector2(worldX, sample.Height + verticalOffset);
            }

            return new Vector2(worldX, verticalOffset);
        }

        public TerrainDifficultySample EvaluateDifficultyAtX(float worldX)
        {
            if (heightGenerator == null)
            {
                return default;
            }

            return heightGenerator.EvaluateDifficulty(worldX);
        }

        /// <summary>
        /// Foundation helper for Phase 6 collectibles and environmental props.
        /// Validates that terrain around worldX has gentle enough slope and finite clearance.
        /// </summary>
        public bool IsSlopeSuitableForPlacement(float worldX, float maxSlopeDegrees, bool allowUnloadedFallback = true)
        {
            if (!TryGetSurfaceSampleAtX(worldX, out TerrainSurfaceSample sample, allowUnloadedFallback))
            {
                return false;
            }

            return Mathf.Abs(sample.SlopeDegrees) <= Mathf.Abs(maxSlopeDegrees);
        }
    }
}
