using System;
using System.Collections.Generic;
using System.Diagnostics;
using HillRacing.Configuration;
using HillRacing.Core;
using HillRacing.Terrain.Generation;
using HillRacing.Terrain.Queries;
using UnityEngine;

namespace HillRacing.Terrain.Streaming
{
    /// <summary>
    /// Coordinates deterministic terrain initialization, chunk building/recycling,
    /// query service binding, generation timing telemetry, and run resets.
    /// </summary>
    public sealed class TerrainGenerator : MonoBehaviour
    {
        [Header("Configuration & Dependencies")]
        [SerializeField] private TerrainConfig terrainConfig;
        [SerializeField] private TerrainChunkPool chunkPool;
        [SerializeField] private bool overrideSeed;
        [SerializeField] private int customSeed = 12345;

        [Header("Debug Gizmos (Scene View)")]
        [SerializeField] private bool drawDebugGizmos = true;
        [SerializeField] private bool drawSampleNormals;

        private readonly Dictionary<int, TerrainChunk> activeChunks = new Dictionary<int, TerrainChunk>(16);
        private readonly List<int> clearScratch = new List<int>(16);
        private readonly Stopwatch generationStopwatch = new Stopwatch();

        private TerrainHeightGenerator heightGenerator;
        private TerrainQueryService queryService;
        private double worldOriginOffsetX;
        private int activeSeed;
        private bool isInitialized;
        private bool isInitialTerrainReady;

        private double lastGenerationMs;
        private double maxGenerationMs;
        private double totalGenerationMs;
        private int totalChunksGenerated;

        public TerrainConfig Config => terrainConfig;
        public TerrainChunkPool ChunkPool => chunkPool;
        public TerrainHeightGenerator HeightGenerator => heightGenerator;
        public TerrainQueryService QueryService => queryService;
        public IReadOnlyDictionary<int, TerrainChunk> ActiveChunks => activeChunks;
        public int ActiveSeed => activeSeed;
        public bool IsInitialized => isInitialized;
        public bool IsInitialTerrainReady => isInitialTerrainReady;
        public int ActiveChunkCount => activeChunks.Count;
        public int PooledChunkCount => chunkPool != null ? chunkPool.InactiveCount : 0;
        public double WorldOriginOffsetX => worldOriginOffsetX;
        public double LastGenerationMs => lastGenerationMs;
        public double MaxGenerationMs => maxGenerationMs;
        public double AverageGenerationMs => totalChunksGenerated > 0 ? totalGenerationMs / totalChunksGenerated : 0.0;
        public int TotalChunksGenerated => totalChunksGenerated;

        public event Action TerrainReady;
        public event Action<int, TerrainChunk> ChunkActivated;
        public event Action<int> ChunkRecycled;

        public void SetTerrainConfig(TerrainConfig newConfig)
        {
            if (newConfig != null)
            {
                terrainConfig = newConfig;
            }
        }

        public void ConfigureForTests(TerrainConfig config, TerrainChunkPool pool, int? seedOverride = null)
        {
            terrainConfig = config;
            chunkPool = pool;
            if (seedOverride.HasValue)
            {
                overrideSeed = true;
                customSeed = seedOverride.Value;
            }
        }

        public bool Initialize(int? seedOverride = null)
        {
            if (terrainConfig == null)
            {
                GameLogger.Error("TerrainGenerator cannot initialize because TerrainConfig is unassigned.");
                return false;
            }

            if (!terrainConfig.Validate(out string configError))
            {
                GameLogger.Error($"TerrainGenerator aborted due to invalid TerrainConfig: {configError}");
                return false;
            }

            if (chunkPool == null)
            {
                GameLogger.Error("TerrainGenerator cannot initialize because TerrainChunkPool is unassigned.");
                return false;
            }

            ReleaseAllActiveChunks();

            activeSeed = seedOverride ?? (overrideSeed ? customSeed : terrainConfig.DefaultWorldSeed);
            worldOriginOffsetX = 0.0;
            heightGenerator = new TerrainHeightGenerator(terrainConfig, activeSeed);

            if (queryService == null)
            {
                queryService = new TerrainQueryService(heightGenerator, activeChunks);
            }
            else
            {
                queryService.Bind(heightGenerator, activeChunks, worldOriginOffsetX);
            }

            chunkPool.Prewarm(terrainConfig.PoolPrewarmCount, terrainConfig.MaxPooledChunks);
            isInitialized = true;
            isInitialTerrainReady = false;
            return true;
        }

        /// <summary>
        /// Synchronously generates the complete initial terrain window around startWorldX
        /// so terrain colliders and visuals are guaranteed ready before vehicle spawning.
        /// </summary>
        public bool EnsureInitialTerrainReady(float startWorldX = 0f)
        {
            if (!isInitialized && !Initialize())
            {
                return false;
            }

            int centerChunk = heightGenerator.GetChunkIndexAtX(startWorldX);
            int minChunk = centerChunk - terrainConfig.MinChunksBehind;
            int maxChunk = centerChunk + terrainConfig.MinChunksAhead;

            for (int index = minChunk; index <= maxChunk; index++)
            {
                if (!EnsureChunkActive(index))
                {
                    GameLogger.Error($"TerrainGenerator failed to generate initial chunk {index}.");
                    return false;
                }
            }

            isInitialTerrainReady = true;
            TerrainReady?.Invoke();
            return true;
        }

        public bool EnsureChunkActive(int chunkIndex)
        {
            if (!isInitialized || heightGenerator == null || chunkPool == null)
            {
                return false;
            }

            if (activeChunks.TryGetValue(chunkIndex, out TerrainChunk existing) && existing != null && existing.IsActiveChunk)
            {
                return true;
            }

            TerrainChunk chunk = chunkPool.Acquire();
            if (chunk == null)
            {
                return false;
            }

            generationStopwatch.Restart();
            chunk.Build(chunkIndex, heightGenerator, terrainConfig, worldOriginOffsetX);
            generationStopwatch.Stop();

            double elapsedMs = generationStopwatch.Elapsed.TotalMilliseconds;
            lastGenerationMs = elapsedMs;
            if (elapsedMs > maxGenerationMs)
            {
                maxGenerationMs = elapsedMs;
            }

            totalGenerationMs += elapsedMs;
            totalChunksGenerated++;

            activeChunks[chunkIndex] = chunk;
            ChunkActivated?.Invoke(chunkIndex, chunk);
            return true;
        }

        public bool RecycleChunk(int chunkIndex)
        {
            if (!activeChunks.TryGetValue(chunkIndex, out TerrainChunk chunk))
            {
                return false;
            }

            activeChunks.Remove(chunkIndex);
            chunkPool?.Release(chunk);
            ChunkRecycled?.Invoke(chunkIndex);
            return true;
        }

        public void ReleaseAllActiveChunks()
        {
            if (activeChunks.Count == 0)
            {
                return;
            }

            clearScratch.Clear();
            foreach (int key in activeChunks.Keys)
            {
                clearScratch.Add(key);
            }

            for (int i = 0; i < clearScratch.Count; i++)
            {
                int key = clearScratch[i];
                if (activeChunks.TryGetValue(key, out TerrainChunk chunk))
                {
                    chunkPool?.Release(chunk);
                    ChunkRecycled?.Invoke(key);
                }
            }

            activeChunks.Clear();
            isInitialTerrainReady = false;
        }

        /// <summary>
        /// Resets terrain streaming cleanly for run restart with either the same seed
        /// (pass null) or a new development test seed.
        /// </summary>
        public bool ResetTerrain(int? newSeed = null, float startWorldX = 0f)
        {
            int seedToUse = newSeed ?? (isInitialized ? activeSeed : (overrideSeed ? customSeed : terrainConfig.DefaultWorldSeed));
            ReleaseAllActiveChunks();
            if (!Initialize(seedToUse))
            {
                return false;
            }

            return EnsureInitialTerrainReady(startWorldX);
        }

        public int GetChunkIndexAtX(float logicalWorldX)
        {
            return heightGenerator != null ? heightGenerator.GetChunkIndexAtX(logicalWorldX) : 0;
        }

        public void GetActiveGeometryStats(out int totalVertices, out int totalColliderPoints)
        {
            totalVertices = 0;
            totalColliderPoints = 0;

            foreach (TerrainChunk chunk in activeChunks.Values)
            {
                if (chunk == null || !chunk.IsActiveChunk)
                {
                    continue;
                }

                totalVertices += chunk.TotalVertexCount;
                totalColliderPoints += chunk.ColliderPointCount;
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (!drawDebugGizmos || activeChunks.Count == 0 || terrainConfig == null)
            {
                return;
            }

            float maxSlopeTan = Mathf.Tan(terrainConfig.AdvancedMaxSlopeDegrees * Mathf.Deg2Rad);

            foreach (TerrainChunk chunk in activeChunks.Values)
            {
                if (chunk == null || !chunk.IsActiveChunk || chunk.SurfacePointsLocal == null)
                {
                    continue;
                }

                Vector3 origin = chunk.transform.position;
                Vector2[] pts = chunk.SurfacePointsLocal;
                int count = chunk.SampleCount;
                if (count < 2)
                {
                    continue;
                }

                // Chunk start/end vertical boundary lines
                Gizmos.color = Color.cyan;
                Vector3 leftStart = origin + new Vector3(pts[0].x, pts[0].y, 0f);
                Gizmos.DrawLine(leftStart + Vector3.down * 4f, leftStart + Vector3.up * 4f);

                for (int i = 0; i < count - 1; i++)
                {
                    Vector3 p0 = origin + new Vector3(pts[i].x, pts[i].y, 0f);
                    Vector3 p1 = origin + new Vector3(pts[i + 1].x, pts[i + 1].y, 0f);
                    float dx = p1.x - p0.x;
                    float slope = dx > 0.0001f ? Mathf.Abs((p1.y - p0.y) / dx) : 0f;

                    // Highlight any slope constraint violation in red; valid segments in green.
                    Gizmos.color = slope > maxSlopeTan * 1.05f ? Color.red : Color.green;
                    Gizmos.DrawLine(p0, p1);

                    if (drawSampleNormals && (i % 8 == 0))
                    {
                        Vector2 normal = new Vector2(-(p1.y - p0.y), dx).normalized;
                        Gizmos.color = Color.yellow;
                        Gizmos.DrawLine(p0, p0 + (Vector3)(normal * 0.6f));
                    }
                }
            }
        }
    }
}
