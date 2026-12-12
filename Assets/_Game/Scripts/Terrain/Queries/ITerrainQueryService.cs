using HillRacing.Terrain.Generation;
using UnityEngine;

namespace HillRacing.Terrain.Queries
{
    public readonly struct TerrainSurfaceSample
    {
        public bool IsValid { get; }
        public bool FromActiveChunk { get; }
        public int ChunkIndex { get; }
        public float WorldX { get; }
        public float Height { get; }
        public float Slope { get; }
        public float SlopeDegrees { get; }
        public Vector2 Normal { get; }
        public Vector2 SurfacePosition => new Vector2(WorldX, Height);

        public TerrainSurfaceSample(
            bool isValid,
            bool fromActiveChunk,
            int chunkIndex,
            float worldX,
            float height,
            float slope,
            Vector2 normal)
        {
            IsValid = isValid;
            FromActiveChunk = fromActiveChunk;
            ChunkIndex = chunkIndex;
            WorldX = worldX;
            Height = height;
            Slope = slope;
            SlopeDegrees = Mathf.Atan(slope) * Mathf.Rad2Deg;
            Normal = normal;
        }

        public static TerrainSurfaceSample Invalid => new TerrainSurfaceSample(false, false, 0, 0f, 0f, 0f, Vector2.up);
    }

    /// <summary>
    /// Reusable terrain query API for vehicle spawning, streaming checks, and future Phase 6
    /// coin/fuel placement, decorative props, and camera look-ahead.
    /// Queries use logical world coordinates and match the authoritative terrain surface.
    /// </summary>
    public interface ITerrainQueryService
    {
        bool TryGetHeightAtX(float worldX, out float height, bool allowUnloadedFallback = true);
        bool TryGetSurfaceNormalAtX(float worldX, out Vector2 normal, bool allowUnloadedFallback = true);
        bool TryGetSlopeAtX(float worldX, out float slope, bool allowUnloadedFallback = true);
        bool TryGetSurfaceSampleAtX(float worldX, out TerrainSurfaceSample sample, bool allowUnloadedFallback = true);
        int GetChunkIndexAtX(float worldX);
        bool IsTerrainReadyAtX(float worldX);
        Vector2 GetSurfacePosition(float worldX, float verticalOffset = 0f, bool allowUnloadedFallback = true);
        TerrainDifficultySample EvaluateDifficultyAtX(float worldX);
        bool IsSlopeSuitableForPlacement(float worldX, float maxSlopeDegrees, bool allowUnloadedFallback = true);
    }
}
