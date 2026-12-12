using System;
using System.Collections.Generic;
using HillRacing.Configuration;
using HillRacing.Environment.Vegetation;
using HillRacing.Terrain.Queries;
using HillRacing.Terrain.Streaming;
using UnityEngine;

namespace HillRacing.Environment.Decorations
{
    /// <summary>
    /// Spawns lightweight visual-only world-space decorations (grass tufts, small flowers, stones)
    /// deterministically along active Phase 4 terrain chunks using ITerrainQueryService.
    /// Decorations carry zero physics colliders and recycle automatically alongside their terrain chunks.
    /// </summary>
    public sealed class TerrainDecorationSpawner : MonoBehaviour
    {
        private struct DecorationEntry
        {
            public SpriteRenderer Renderer;
            public float BaseAngleZ;
            public float SwayPhase;
            public float SwayMultiplier;
        }

        [SerializeField] private Transform decorationsParent;
        [SerializeField] private EnvironmentObjectPool objectPool;

        private readonly Dictionary<int, List<DecorationEntry>> chunkDecorations = new Dictionary<int, List<DecorationEntry>>(16);
        private readonly List<int> recycleScratch = new List<int>(16);

        private EnvironmentConfig config;
        private TerrainGenerator terrainGenerator;
        private float swayClock;
        private int activeDecorationCount;
        private bool isInitialized;

        public int ActiveDecorationCount => activeDecorationCount;
        public int DecoratedChunkCount => chunkDecorations.Count;

        public void ConfigureForTests(Transform parent, EnvironmentObjectPool pool)
        {
            decorationsParent = parent;
            objectPool = pool;
        }

        public void Initialize(EnvironmentConfig environmentConfig, TerrainGenerator generator)
        {
            config = environmentConfig;
            terrainGenerator = generator;

            if (decorationsParent == null)
            {
                decorationsParent = transform;
            }

            if (objectPool == null)
            {
                objectPool = GetComponent<EnvironmentObjectPool>();
                if (objectPool == null)
                {
                    objectPool = gameObject.AddComponent<EnvironmentObjectPool>();
                }
            }

            objectPool.Configure(decorationsParent, config != null ? config.MaxPooledDecorations : 96);
            ClearAllDecorations();
            swayClock = 0f;
            isInitialized = config != null;
        }

        public void SyncWithActiveTerrain(float deltaTime)
        {
            if (!isInitialized || config == null || terrainGenerator == null || !terrainGenerator.IsInitialized)
            {
                return;
            }

            IReadOnlyDictionary<int, TerrainChunk> activeChunks = terrainGenerator.ActiveChunks;
            if (activeChunks == null)
            {
                return;
            }

            // 1. Recycle decorations whose parent terrain chunks are no longer active
            recycleScratch.Clear();
            foreach (int chunkIdx in chunkDecorations.Keys)
            {
                if (!activeChunks.ContainsKey(chunkIdx))
                {
                    recycleScratch.Add(chunkIdx);
                }
            }

            for (int i = 0; i < recycleScratch.Count; i++)
            {
                RecycleChunkDecorations(recycleScratch[i]);
            }

            // 2. Populate newly active terrain chunks deterministically
            ITerrainQueryService query = terrainGenerator.QueryService;
            if (query != null && config.DecorationDensityPer10Units > 0.01f)
            {
                foreach (KeyValuePair<int, TerrainChunk> kvp in activeChunks)
                {
                    if (kvp.Value == null || !kvp.Value.IsActiveChunk || chunkDecorations.ContainsKey(kvp.Key))
                    {
                        continue;
                    }

                    SpawnDecorationsForChunk(kvp.Key, kvp.Value, query);
                }
            }

            // 3. Shared gentle breeze animation for grass/flower tufts
            float swayAmp = config.VegetationSwayAmplitudeDegrees * 1.15f;
            if (swayAmp > 0.01f && activeDecorationCount > 0)
            {
                swayClock += Mathf.Max(0f, deltaTime);
                float omega = config.VegetationSwaySpeed * 1.25f;

                foreach (List<DecorationEntry> list in chunkDecorations.Values)
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        DecorationEntry entry = list[i];
                        if (entry.Renderer == null || entry.SwayMultiplier <= 0.001f)
                        {
                            continue;
                        }

                        float zAngle = entry.BaseAngleZ + (Mathf.Sin((swayClock * omega) + entry.SwayPhase) * swayAmp * entry.SwayMultiplier);
                        entry.Renderer.transform.localRotation = Quaternion.Euler(0f, 0f, zAngle);
                    }
                }
            }
        }

        public void ClearAllDecorations()
        {
            foreach (List<DecorationEntry> list in chunkDecorations.Values)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    objectPool?.Release(list[i].Renderer);
                }
            }

            chunkDecorations.Clear();
            activeDecorationCount = 0;
        }

        private void RecycleChunkDecorations(int chunkIndex)
        {
            if (!chunkDecorations.TryGetValue(chunkIndex, out List<DecorationEntry> list))
            {
                return;
            }

            for (int i = 0; i < list.Count; i++)
            {
                objectPool?.Release(list[i].Renderer);
            }

            activeDecorationCount = Mathf.Max(0, activeDecorationCount - list.Count);
            chunkDecorations.Remove(chunkIndex);
        }

        private void SpawnDecorationsForChunk(int chunkIndex, TerrainChunk chunk, ITerrainQueryService query)
        {
            float chunkLen = chunk.ChunkLength;
            int seed = config.EnvironmentSeed ^ terrainGenerator.ActiveSeed;
            int slots = ComputeDecorationSlotsForChunk(chunkLen, config.DecorationDensityPer10Units);

            List<DecorationEntry> spawned = new List<DecorationEntry>(slots);
            Sprite[] sprites = config.TerrainDecorationSprites;
            string sortLayer = string.IsNullOrEmpty(config.DecorationSortingLayerName) ? "Terrain" : config.DecorationSortingLayerName;

            for (int s = 0; s < slots; s++)
            {
                int slotHashKey = (chunkIndex * 97) + s;
                double presence = VegetationController.DeterministicHash01(slotHashKey, seed, 101);
                if (presence < 0.28)
                {
                    continue;
                }

                float slotStep = chunkLen / Mathf.Max(1, slots);
                float jitter = ((float)VegetationController.DeterministicHash01(slotHashKey, seed, 113) - 0.5f) * (slotStep * 0.65f);
                float localX = Mathf.Clamp(((s + 0.5f) * slotStep) + jitter, 0.75f, chunkLen - 0.75f);
                float worldX = (float)(chunk.StartWorldX + localX);

                // Keep immediate vehicle spawn area uncluttered
                if (Mathf.Abs(worldX) < 3.0f)
                {
                    continue;
                }

                if (!query.TryGetSurfaceSampleAtX(worldX, out TerrainSurfaceSample sample, allowUnloadedFallback: false))
                {
                    continue;
                }

                if (Mathf.Abs(sample.SlopeDegrees) > config.MaxDecorationSlopeDegrees)
                {
                    continue;
                }

                Sprite chosen = null;
                int spriteIdx = 0;
                if (sprites != null && sprites.Length > 0)
                {
                    spriteIdx = (int)(VegetationController.DeterministicHash01(slotHashKey, seed, 127) * sprites.Length) % sprites.Length;
                    chosen = sprites[spriteIdx];
                }

                SpriteRenderer sr = objectPool.Acquire("TerrainDecoration", decorationsParent);
                sr.sprite = chosen;
                sr.sortingLayerName = sortLayer;
                sr.sortingOrder = config.DecorationSortingOrder;
                sr.color = Color.white;
                sr.flipX = VegetationController.DeterministicHash01(slotHashKey, seed, 139) > 0.5;

                float scaleT = (float)VegetationController.DeterministicHash01(slotHashKey, seed, 149);
                float scale = Mathf.Lerp(config.DecorationMinScale, config.DecorationMaxScale, scaleT);

                bool isVerticalProp = IsVerticalLandmark(chosen);
                bool isRigidProp = IsRigidDecoration(chosen);

                float unityX = (float)(worldX - terrainGenerator.WorldOriginOffsetX);
                float extraEmbed = isVerticalProp ? -0.10f : 0f;
                float surfaceY = sample.Height + config.DecorationVerticalOffset + extraEmbed;
                float slopeAngle = isVerticalProp
                    ? Mathf.Clamp(sample.SlopeDegrees * 0.15f, -6f, 6f)
                    : Mathf.Clamp(sample.SlopeDegrees, -30f, 30f);

                sr.transform.position = new Vector3(unityX, surfaceY, config.DecorationDepthZ);
                sr.transform.localScale = new Vector3(scale, scale, 1f);
                sr.transform.localRotation = Quaternion.Euler(0f, 0f, slopeAngle);

                spawned.Add(new DecorationEntry
                {
                    Renderer = sr,
                    BaseAngleZ = slopeAngle,
                    SwayPhase = (float)(VegetationController.DeterministicHash01(slotHashKey, seed, 163) * Math.PI * 2.0),
                    SwayMultiplier = isRigidProp ? 0f : 1f
                });
            }

            chunkDecorations[chunkIndex] = spawned;
            activeDecorationCount += spawned.Count;
        }

        internal static bool IsRigidDecoration(Sprite sprite)
        {
            if (sprite == null)
            {
                return false;
            }

            string n = sprite.name;
            return n.IndexOf("Stone", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Rock", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Crystal", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Stalagmite", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("IceShard", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Cactus", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Lamp", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Sign", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Beacon", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsVerticalLandmark(Sprite sprite)
        {
            if (sprite == null)
            {
                return false;
            }

            string n = sprite.name;
            return n.IndexOf("Lamp", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Sign", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Beacon", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Cactus", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Pine", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Tree", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Stalagmite", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static int ComputeDecorationSlotsForChunk(float chunkLength, float densityPer10Units)
        {
            if (chunkLength <= 0f || densityPer10Units <= 0f)
            {
                return 0;
            }

            return Mathf.Clamp(Mathf.RoundToInt((chunkLength / 10f) * densityPer10Units), 1, 24);
        }
    }
}
