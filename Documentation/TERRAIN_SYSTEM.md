# Terrain System Design — Hill Climb Race

**Status:** **Phase 4 Countryside Endless Terrain Implemented** (Roslyn compile & static integrity `PASS`; Unity Editor Play Mode verification & profiling `NOT VERIFIED`) — Additional biome modifiers & stages remain **Planned (Phase 10 & Phase 13)**; collectibles placement logic remains **Planned (Phase 6)**.

For complete Phase 4 implementation specifications, see:
- [TERRAIN_ARCHITECTURE.md](TERRAIN_ARCHITECTURE.md) — Selected custom mesh + `EdgeCollider2D` architecture & `TerrainChunk.prefab`
- [TERRAIN_GENERATION.md](TERRAIN_GENERATION.md) — Deterministic 64-bit SplitMix64 height, segment & constraint pipeline
- [TERRAIN_RENDERING.md](TERRAIN_RENDERING.md) — Soil mesh, normal-aligned grass ribbon, textures & URP materials
- [TERRAIN_COLLISIONS.md](TERRAIN_COLLISIONS.md) — `EdgeCollider2D` parity & ghost adjacent boundary points
- [TERRAIN_STREAMING.md](TERRAIN_STREAMING.md) — Dynamic streaming window, chunk pooling, `ITerrainQueryService` & spawn/reset
- [TERRAIN_DIFFICULTY.md](TERRAIN_DIFFICULTY.md) — Distance-based difficulty tiers & recovery cadence
- [TERRAIN_PERFORMANCE.md](TERRAIN_PERFORMANCE.md) — Geometry budgets, zero-GC patterns & profiling status

---

## 1. Implemented Capabilities (Phase 4)

- **Selected Architecture:** Custom procedural mesh (`SoilMesh` + `GrassSurface`) with static `EdgeCollider2D` on layer `Ground (6)` per pooled `TerrainChunk` (zero `com.unity.2d.spriteshape` dependency added).
- **Deterministic Seed Generation (`TerrainHeightGenerator`):** 64-bit SplitMix64 lattice noise + quintic interpolation + smooth `32`-unit macro-segment blending (`Flat`, `GentleRollingHills`, `MediumHills`, `SteepHills`, `Valley`, `SmallBumps`, `JumpOpportunity`, `Recovery`), flat safe starting pad (`[-20 .. +20]`), analytical slope/curvature bounding, and 5-tap Gaussian curvature smoothing.
- **Seamless Chunk Boundaries:** Shared 64-bit integer sample indices, `EdgeCollider2D.useAdjacentStartPoint` / `useAdjacentEndPoint`, ghost-point grass normals, and integer-shifted seamless world UVs.
- **Streaming & Object Pooling (`TerrainStreamingController`, `TerrainChunkPool`, `TerrainGenerator`):** Prewarmed pool (`9` chunks, max retained `16`), dynamic velocity + camera-aware window (`minChunksBehind = 2`, `minChunksAhead = 5`), reverse driving with negative chunk indices, and synchronous initial terrain generation before vehicle spawning (`GameplayTerrainBootstrap`).
- **Authoritative Query API (`ITerrainQueryService` / `TerrainQueryService`):** Active-chunk 1:1 segment interpolation + optional deterministic unloaded fallback for height, slope, normal, readiness, and Phase 6 `IsSlopeSuitableForPlacement`.

---

## 2. Biome Modifiers (Foundation Ready — Stages Planned Phases 10 & 13)

`TerrainConfig` (`Assets/_Game/ScriptableObjects/Stages/Terrain_Countryside_Default.asset`) already exposes `TerrainSurfaceType` (`CountrysideGrassDirt`, `Dirt`, `Sand`, `Snow`, `Ice`, `Asphalt`, `Rock`), `GroundPhysicsMaterial`, `SoilMaterial`, `GrassMaterial`, and difficulty progression `AnimationCurve`s so future biomes (Arctic, Desert, Moon, Highway) plug directly into `TerrainGenerator` without code changes.
