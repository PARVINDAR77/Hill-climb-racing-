# Collectible System — Hill Climb Race

**Status:** Implemented (Phase 6)  
**Primary Scripts:** `CollectibleBase.cs`, `CoinCollectible.cs`, `FuelCollectible.cs`, `CollectiblePool.cs`, `CollectibleSpawner.cs`, `CollectibleSpawnConfig.cs`  
**Prefabs:** `Assets/_Game/Prefabs/Collectibles/CoinCollectible.prefab`, `FuelCollectible.prefab`  
**Config:** `Assets/_Game/ScriptableObjects/Gameplay/CollectibleSpawn_Default.asset`

---

## 1. Collectible Architecture

- All collectibles sit on physics layer `Collectibles (10)` with `CircleCollider2D.isTrigger = true` and `SpriteRenderer` on sorting layer `Collectibles (100009)`.
- **Duplicate Collection Prevention:** Both `CollectibleBase.TryCollect()` (`isCollected` latch + immediate trigger disable) AND `CollectibleSpawner` (`collectedCoinKeys` / `collectedFuelKeys` per run) prevent double collection or re-collecting after reversing across recycled terrain chunks.
- **Collection Animation:** Collected items play a lightweight zero-allocation upward float + scale pop + alpha fade animation before deactivating.

---

## 2. Coin Value Tiers & Patterns

| Distance Window | Coin Tier | Value | Sprite |
|---|---:|---:|---|
| `0 – 149 m` | Tier 0 | `5` | `SPR_COL_Coin_5.png` |
| `150 – 399 m` | Tier 1 | `25` | `SPR_COL_Coin_25.png` |
| `400 – 899 m` | Tier 2 | `100` | `SPR_COL_Coin_100.png` |
| `900 m+` | Tier 3 | `500` | `SPR_COL_Coin_500.png` |

Patterns deterministically selected per chunk using `TerrainGenerator.ActiveSeed`:
- **Hill-Following Row** (tracks exact terrain surface contour at `+0.95` units)
- **Straight Row** (level horizon arc clamped safely above grass)
- **Valley Arc** (dips gently into bowls)
- **Jump Arc** (elevated parabolic arc up to `+1.85` units extra height, clamped to remain reachable)

---

## 3. Guaranteed Fuel Placement & Pooling

- `CollectibleSpawner.ComputeGuaranteedFuelPositionsInRange(...)` places fuel cans on a deterministic slot schedule (`firstFuelDistanceMeters = 75m`, spacing `65–105m`), eliminating unfair random fuel droughts.
- Each fuel slot probes `ITerrainQueryService.TryGetSurfaceSampleAtX` and nudges horizontally if the nominal X sits on an excessive slope (`> 30°`) so every fuel can is physically reachable.
- `CollectiblePool` prewarms `48` coins (`max 128`) and `6` fuel cans (`max 16`) and recycles items automatically whenever `TerrainGenerator.ChunkRecycled` fires.
