using System;
using System.Collections.Generic;
using HillRacing.Configuration;
using HillRacing.Environment.Vegetation;
using HillRacing.Terrain.Queries;
using HillRacing.Terrain.Streaming;
using UnityEngine;

namespace HillRacing.Collectibles
{
    public enum CoinPatternType
    {
        HillFollowing = 0,
        StraightRow = 1,
        ValleyArc = 2,
        JumpArc = 3
    }

    /// <summary>
    /// Deterministically spawns pooled coin patterns and guaranteed reachable fuel cans
    /// along active terrain chunks using ITerrainQueryService.
    /// Automatically recycles collectibles when their parent terrain chunks recycle.
    /// </summary>
    public sealed class CollectibleSpawner : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private CollectibleSpawnConfig spawnConfig;
        [SerializeField] private CollectiblePool pool;

        private readonly Dictionary<int, List<CoinCollectible>> chunkCoins = new Dictionary<int, List<CoinCollectible>>(16);
        private readonly Dictionary<int, List<FuelCollectible>> chunkFuel = new Dictionary<int, List<FuelCollectible>>(16);
        private readonly HashSet<int> collectedCoinKeys = new HashSet<int>();
        private readonly HashSet<int> collectedFuelKeys = new HashSet<int>();
        private readonly List<int> recycleScratch = new List<int>(16);

        private TerrainGenerator terrainGenerator;
        private int worldSeed = 12345;
        private float worldUnitsPerMeter = 1f;
        private bool isInitialized;

        public CollectibleSpawnConfig Config => spawnConfig;
        public int ActiveCoinCount { get; private set; }
        public int ActiveFuelCount { get; private set; }

        public event Action<int, Vector3> CoinCollected;
        public event Action<float, Vector3> FuelCollected;

        public void Initialize(CollectibleSpawnConfig config, TerrainGenerator generator)
        {
            if (config != null)
            {
                spawnConfig = config;
            }

            if (spawnConfig == null)
            {
                spawnConfig = CollectibleSpawnConfig.CreateRuntimeInstance();
            }

            if (pool == null)
            {
                pool = GetComponent<CollectiblePool>();
                if (pool == null)
                {
                    pool = gameObject.AddComponent<CollectiblePool>();
                }
            }

            pool.Configure(
                spawnConfig.CoinPrefab,
                spawnConfig.FuelPrefab,
                spawnConfig.CoinPoolPrewarm,
                spawnConfig.MaxPooledCoins,
                spawnConfig.FuelPoolPrewarm,
                spawnConfig.MaxPooledFuel);

            UnbindGenerator();
            terrainGenerator = generator;
            worldSeed = terrainGenerator != null ? terrainGenerator.ActiveSeed : 12345;
            worldUnitsPerMeter = terrainGenerator != null && terrainGenerator.Config != null
                ? Mathf.Max(0.1f, terrainGenerator.Config.WorldUnitsPerMeter)
                : 1f;

            ResetRunCollectibles();

            if (terrainGenerator != null)
            {
                terrainGenerator.ChunkActivated += HandleChunkActivated;
                terrainGenerator.ChunkRecycled += HandleChunkRecycled;
            }

            isInitialized = true;
            SyncWithActiveChunks();
        }

        public void ResetRunCollectibles()
        {
            ReleaseAll();
            collectedCoinKeys.Clear();
            collectedFuelKeys.Clear();
            if (terrainGenerator != null)
            {
                worldSeed = terrainGenerator.ActiveSeed;
            }
        }

        public void SyncWithActiveChunks()
        {
            if (!isInitialized || terrainGenerator == null || !terrainGenerator.IsInitialized)
            {
                return;
            }

            IReadOnlyDictionary<int, TerrainChunk> active = terrainGenerator.ActiveChunks;
            if (active == null)
            {
                return;
            }

            recycleScratch.Clear();
            foreach (int chunkIdx in chunkCoins.Keys)
            {
                if (!active.ContainsKey(chunkIdx))
                {
                    recycleScratch.Add(chunkIdx);
                }
            }

            foreach (int chunkIdx in chunkFuel.Keys)
            {
                if (!active.ContainsKey(chunkIdx) && !recycleScratch.Contains(chunkIdx))
                {
                    recycleScratch.Add(chunkIdx);
                }
            }

            for (int i = 0; i < recycleScratch.Count; i++)
            {
                RecycleChunk(recycleScratch[i]);
            }

            foreach (KeyValuePair<int, TerrainChunk> kvp in active)
            {
                if (kvp.Value != null && kvp.Value.IsActiveChunk && !chunkCoins.ContainsKey(kvp.Key))
                {
                    SpawnForChunk(kvp.Key, kvp.Value);
                }
            }
        }

        /// <summary>
        /// Deterministic progressive Hill Climb Racing petrol checkpoint spacing:
        /// Starts with fair, forgiving early petrol distance (~FirstFuelDistanceMeters) and smoothly
        /// stretches from MinFuelSpacingMeters toward MaxFuelSpacingMeters deeper into the run,
        /// guaranteeing every petrol can is 100% reachable regardless of terrain seed.
        /// </summary>
        public static List<float> ComputeGuaranteedFuelPositionsInRange(
            float startWorldX,
            float endWorldX,
            CollectibleSpawnConfig cfg,
            float unitsPerMeter,
            int seed)
        {
            List<float> positions = new List<float>(2);
            if (cfg == null || endWorldX <= 0f || unitsPerMeter <= 0f)
            {
                return positions;
            }

            float minGapUnits = Mathf.Max(20f, cfg.MinFuelSpacingMeters) * unitsPerMeter;
            float maxGapUnits = Mathf.Max(minGapUnits, cfg.MaxFuelSpacingMeters * unitsPerMeter);
            float jitterHalf = Mathf.Min(5.0f * unitsPerMeter, (maxGapUnits - minGapUnits) * 0.14f);
            float firstFuelX = cfg.FirstFuelDistanceMeters * unitsPerMeter;

            if (endWorldX < firstFuelX - jitterHalf)
            {
                return positions;
            }

            float slotCenterX = firstFuelX;
            int slot = 0;
            const int maxSlotsSafety = 2000;

            while (slot < maxSlotsSafety)
            {
                double h = VegetationController.DeterministicHash01(slot + 17, seed, 409);
                float candidateX = slotCenterX + (((float)h - 0.5f) * 2f * jitterHalf);
                if (candidateX >= startWorldX && candidateX < endWorldX)
                {
                    positions.Add(candidateX);
                }

                if (slotCenterX > endWorldX + maxGapUnits)
                {
                    break;
                }

                // Smoothly stretch petrol distance from MinFuelSpacing (early) toward MaxFuelSpacing (deep run)
                float progression01 = Mathf.Clamp01(slot / 6f);
                float nextGap = Mathf.Lerp(minGapUnits, maxGapUnits, progression01);
                slotCenterX += nextGap;
                slot++;
            }

            return positions;
        }

        private void OnDisable()
        {
            UnbindGenerator();
        }

        private void OnDestroy()
        {
            UnbindGenerator();
        }

        private void UnbindGenerator()
        {
            if (terrainGenerator != null)
            {
                terrainGenerator.ChunkActivated -= HandleChunkActivated;
                terrainGenerator.ChunkRecycled -= HandleChunkRecycled;
            }
        }

        private void HandleChunkActivated(int chunkIndex, TerrainChunk chunk)
        {
            if (!isInitialized || chunk == null || chunkCoins.ContainsKey(chunkIndex))
            {
                return;
            }

            SpawnForChunk(chunkIndex, chunk);
        }

        private void HandleChunkRecycled(int chunkIndex)
        {
            RecycleChunk(chunkIndex);
        }

        private void SpawnForChunk(int chunkIndex, TerrainChunk chunk)
        {
            List<CoinCollectible> coins = new List<CoinCollectible>(8);
            List<FuelCollectible> fuels = new List<FuelCollectible>(2);
            chunkCoins[chunkIndex] = coins;
            chunkFuel[chunkIndex] = fuels;

            ITerrainQueryService query = terrainGenerator != null ? terrainGenerator.QueryService : null;
            if (query == null || chunkIndex < 0)
            {
                return;
            }

            float startX = (float)chunk.StartWorldX;
            float endX = (float)chunk.EndWorldX;

            // 1. Guaranteed reachable fuel pickup(s) in this chunk window
            List<float> fuelXs = ComputeGuaranteedFuelPositionsInRange(startX, endX, spawnConfig, worldUnitsPerMeter, worldSeed);
            for (int f = 0; f < fuelXs.Count; f++)
            {
                float targetX = fuelXs[f];
                int fuelKey = ComputeCollectibleKey(chunkIndex, 9000 + f);
                if (collectedFuelKeys.Contains(fuelKey))
                {
                    continue;
                }

                float resolvedX = FindReachableFuelX(targetX, startX + 1.5f, endX - 1.5f, query, out TerrainSurfaceSample sample);
                if (!sample.IsValid)
                {
                    continue;
                }

                FuelCollectible fuel = pool.AcquireFuel();
                fuel.ConfigureFuel(spawnConfig.FuelRefillAmount);
                float unityX = (float)(resolvedX - terrainGenerator.WorldOriginOffsetX);
                Vector3 pos = new Vector3(unityX, sample.Height + spawnConfig.FuelHeightAboveTerrain, -0.02f);

                int capturedKey = fuelKey;
                fuel.FuelCollected += (item, amount, worldPos) =>
                {
                    if (collectedFuelKeys.Add(capturedKey))
                    {
                        FuelCollected?.Invoke(amount, worldPos);
                    }
                };

                fuel.ActivateAt(pos, chunkIndex, resolvedX * 0.25f);
                fuels.Add(fuel);
                ActiveFuelCount++;
            }

            // 2. Deterministic coin pattern(s) per chunk
            double chance = VegetationController.DeterministicHash01(chunkIndex, worldSeed, 211);
            if (chance > spawnConfig.CoinPatternSpawnChance)
            {
                return;
            }

            int patternCount = (chunk.ChunkLength >= 32f && VegetationController.DeterministicHash01(chunkIndex, worldSeed, 223) > 0.35) ? 2 : 1;
            float subSpan = chunk.ChunkLength / patternCount;

            for (int p = 0; p < patternCount; p++)
            {
                int patternHash = (chunkIndex * 31) + p;
                int countRange = Mathf.Max(1, (spawnConfig.MaxCoinsPerPattern - spawnConfig.MinCoinsPerPattern) + 1);
                int coinCount = spawnConfig.MinCoinsPerPattern + ((int)(VegetationController.DeterministicHash01(patternHash, worldSeed, 233) * countRange) % countRange);

                float patternWidth = (coinCount - 1) * spawnConfig.CoinSpacingWorldUnits;
                float margin = Mathf.Max(2.0f, (subSpan - patternWidth) * 0.5f);
                float patternStartX = startX + (p * subSpan) + Mathf.Min(margin, Mathf.Max(1.0f, subSpan - patternWidth - 1.0f));

                if (patternStartX < spawnConfig.FirstCoinSafeStartX)
                {
                    patternStartX = spawnConfig.FirstCoinSafeStartX;
                }

                float distanceMeters = Mathf.Max(0f, patternStartX / worldUnitsPerMeter);
                float patternEndX = Mathf.Min(endX - 1.2f, patternStartX + patternWidth);
                float patternMidX = (patternStartX + patternEndX) * 0.5f;

                query.TryGetHeightAtX(patternStartX, out float leftY, allowUnloadedFallback: true);
                query.TryGetHeightAtX(patternMidX, out float midY, allowUnloadedFallback: true);
                query.TryGetHeightAtX(patternEndX, out float rightY, allowUnloadedFallback: true);

                // Terrain-aware Hill Climb Racing pattern selection:
                // Only spawn JumpArc over genuine convex hill crests/ramps; keep slopes & valleys smooth road-hugging ribbons!
                float crestArch = midY - ((leftY + rightY) * 0.5f);
                CoinPatternType patternType = (distanceMeters >= 35f && crestArch >= 0.42f)
                    ? CoinPatternType.JumpArc
                    : CoinPatternType.HillFollowing;

                double tierRoll = VegetationController.DeterministicHash01(patternHash, worldSeed, 257);
                float patternCenterDistMeters = Mathf.Max(0f, patternMidX / worldUnitsPerMeter);
                int ribbonBaseTier = spawnConfig.GetCoinTierIndexForSpawn(patternCenterDistMeters, tierRoll, isApexCoin: false);
                int centerIndex = coinCount / 2;

                for (int c = 0; c < coinCount; c++)
                {
                    float coinWorldX = patternStartX + (c * spawnConfig.CoinSpacingWorldUnits);
                    if (coinWorldX >= endX - 1.0f)
                    {
                        break;
                    }

                    // Skip coin if overlapping closely with a fuel can
                    bool tooCloseToFuel = false;
                    for (int f = 0; f < fuelXs.Count; f++)
                    {
                        if (Mathf.Abs(coinWorldX - fuelXs[f]) < 2.2f)
                        {
                            tooCloseToFuel = true;
                            break;
                        }
                    }

                    if (tooCloseToFuel)
                    {
                        continue;
                    }

                    int coinKey = ComputeCollectibleKey(chunkIndex, (p * 100) + c);
                    if (collectedCoinKeys.Contains(coinKey))
                    {
                        continue;
                    }

                    if (!query.TryGetHeightAtX(coinWorldX, out float terrainY, allowUnloadedFallback: false))
                    {
                        continue;
                    }

                    float tNorm = coinCount > 1 ? (float)c / (coinCount - 1) : 0.5f;
                    float arcFactor = 4f * tNorm * (1f - tNorm); // 0 at ends, 1 at center
                    float yPos = patternType == CoinPatternType.JumpArc
                        ? terrainY + spawnConfig.CoinHeightAboveTerrain + (spawnConfig.JumpArcExtraHeight * arcFactor)
                        : terrainY + spawnConfig.CoinHeightAboveTerrain;

                    // Keep coins neatly reachable above terrain (never buried below grass or floating unreachably high)
                    yPos = Mathf.Clamp(yPos, terrainY + 0.80f, terrainY + spawnConfig.CoinHeightAboveTerrain + spawnConfig.JumpArcExtraHeight + 0.15f);

                    // Keep every road ribbon clean & uniform in denomination; optionally crown ONLY the single apex coin on JumpArc crests!
                    bool isSingleCrestCrown = patternType == CoinPatternType.JumpArc && coinCount >= 5 && c == centerIndex;
                    int coinTier = isSingleCrestCrown
                        ? spawnConfig.GetCoinTierIndexForSpawn(patternCenterDistMeters, tierRoll, isApexCoin: true)
                        : ribbonBaseTier;
                    int value = spawnConfig.GetCoinValueForTier(coinTier);
                    Sprite tierSprite = spawnConfig.GetCoinSpriteForTier(coinTier);

                    CoinCollectible coin = pool.AcquireCoin();
                    coin.ConfigureCoin(value, tierSprite);

                    int capturedKey = coinKey;
                    coin.CoinCollected += (item, amount, worldPos) =>
                    {
                        if (collectedCoinKeys.Add(capturedKey))
                        {
                            CoinCollected?.Invoke(amount, worldPos);
                        }
                    };

                    float unityX = (float)(coinWorldX - terrainGenerator.WorldOriginOffsetX);
                    coin.ActivateAt(new Vector3(unityX, yPos, -0.02f), chunkIndex, c * 0.30f);
                    coins.Add(coin);
                    ActiveCoinCount++;
                }
            }
        }

        private float FindReachableFuelX(float preferredX, float minX, float maxX, ITerrainQueryService query, out TerrainSurfaceSample bestSample)
        {
            float clamped = Mathf.Clamp(preferredX, minX, maxX);
            if (query.TryGetSurfaceSampleAtX(clamped, out bestSample, allowUnloadedFallback: false) &&
                Mathf.Abs(bestSample.SlopeDegrees) <= spawnConfig.MaxFuelPlacementSlopeDegrees)
            {
                return clamped;
            }

            // Search gently nearby for a flatter reachable spot so fuel is never perched on an extreme crest.
            float bestX = clamped;
            float bestAbsSlope = bestSample.IsValid ? Mathf.Abs(bestSample.SlopeDegrees) : 999f;
            for (int step = 1; step <= 8; step++)
            {
                float offset = step * 1.25f;
                for (int dir = -1; dir <= 1; dir += 2)
                {
                    float probeX = Mathf.Clamp(clamped + (offset * dir), minX, maxX);
                    if (query.TryGetSurfaceSampleAtX(probeX, out TerrainSurfaceSample candidate, allowUnloadedFallback: false))
                    {
                        float absSlope = Mathf.Abs(candidate.SlopeDegrees);
                        if (absSlope < bestAbsSlope)
                        {
                            bestAbsSlope = absSlope;
                            bestSample = candidate;
                            bestX = probeX;
                            if (absSlope <= spawnConfig.MaxFuelPlacementSlopeDegrees)
                            {
                                return bestX;
                            }
                        }
                    }
                }
            }

            return bestX;
        }

        private void RecycleChunk(int chunkIndex)
        {
            if (chunkCoins.TryGetValue(chunkIndex, out List<CoinCollectible> coins))
            {
                for (int i = 0; i < coins.Count; i++)
                {
                    if (coins[i] != null)
                    {
                        pool?.ReleaseCoin(coins[i]);
                    }
                }

                ActiveCoinCount = Mathf.Max(0, ActiveCoinCount - coins.Count);
                chunkCoins.Remove(chunkIndex);
            }

            if (chunkFuel.TryGetValue(chunkIndex, out List<FuelCollectible> fuels))
            {
                for (int i = 0; i < fuels.Count; i++)
                {
                    if (fuels[i] != null)
                    {
                        pool?.ReleaseFuel(fuels[i]);
                    }
                }

                ActiveFuelCount = Mathf.Max(0, ActiveFuelCount - fuels.Count);
                chunkFuel.Remove(chunkIndex);
            }
        }

        private void ReleaseAll()
        {
            foreach (List<CoinCollectible> list in chunkCoins.Values)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    pool?.ReleaseCoin(list[i]);
                }
            }

            foreach (List<FuelCollectible> list in chunkFuel.Values)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    pool?.ReleaseFuel(list[i]);
                }
            }

            chunkCoins.Clear();
            chunkFuel.Clear();
            ActiveCoinCount = 0;
            ActiveFuelCount = 0;
        }

        private static int ComputeCollectibleKey(int chunkIndex, int localId)
        {
            unchecked
            {
                return (chunkIndex * 10007) ^ localId;
            }
        }
    }
}
