# Terrain Architecture — Hill Climb Race

**Phase:** Phase 4 — Procedural Endless Terrain Generation, Terrain Rendering, Collision & Chunk Management  
**Engine:** Unity `6000.6.12f1` (URP `17.6.0`, Unity 2D Physics)  
**Status:** Implemented (Roslyn compilation `PASS`, static asset/YAML integrity verified; Unity Editor Play Mode & Test Runner execution `NOT VERIFIED`)

---

## 1. Selected Terrain Architecture

- **Selected Option:** **Option A — Custom Procedural Mesh (`MeshFilter` + `MeshRenderer`) with `EdgeCollider2D`** per pooled `TerrainChunk`.
- **Evaluated Alternative:** Option B — Unity 2D Sprite Shape (`com.unity.2d.spriteshape`, not installed in `Packages/manifest.json`).

### Reasons for Selection
1. **Zero Extra Package Dependencies:** Avoids adding `com.unity.2d.spriteshape` and its spline-tessellation overhead while keeping `Packages/manifest.json` lean and offline-ready.
2. **Single Authoritative Height Representation:** One exact sample array (`Vector2[StepsPerChunk + 1]` plus 2 deterministic adjacent ghost points) drives Soil mesh vertices, Grass ribbon vertices, `EdgeCollider2D` points, and `TerrainQueryService` queries simultaneously — eliminating visual-vs-physical drift.
3. **Predictable Mobile Performance & Memory Reuse:** Pooled `TerrainChunk` instances reuse preallocated `Mesh` objects (`MarkDynamic()`), vertex/UV/triangle arrays (`TerrainMeshBuffers`), and exact collider buffers with zero per-frame managed allocations during steady-state driving.
4. **Native Chunk-Seam Perfection:** Explicit world-space integer-shifted UVs, shared boundary normals via ghost samples, and `EdgeCollider2D.useAdjacentStartPoint` / `useAdjacentEndPoint` prevent both visual cracks and Box2D phantom wheel snags.

### Trade-offs & Limitations
- Does not include a visual hand-authored spline inspector (not required for endless procedural hills).
- Complex caves, overhangs, or multi-level bridges cannot be represented by a single-valued heightfield `y(x)` and will be layered as separate modular prefabs in later phases if needed.

---

## 2. Reusable `TerrainChunk.prefab` Hierarchy

Asset path: `Assets/_Game/Prefabs/Terrain/TerrainChunk.prefab`.

```text
TerrainChunk (Layer: Ground [6], TerrainChunk component)
├── SoilMesh (Local Z: 0.2, MeshFilter, MeshRenderer -> MAT_Countryside_Soil, SortingLayer: Terrain / Order 0)
├── GrassSurface (Local Z: 0.1, MeshFilter, MeshRenderer -> MAT_Countryside_Grass, SortingLayer: Terrain / Order 1)
└── GroundCollider (Layer: Ground [6], Local Z: 0.0, EdgeCollider2D -> PM_Ground_Default; NO dynamic Rigidbody2D)
```

---

## 3. Component Architecture & Namespace Layout

| Script | Namespace | Responsibility |
|---|---|---|
| `TerrainConfig` | `HillRacing.Configuration` | ScriptableObject holding terrain ID, seed, geometry, noise/constraints, difficulty curves, recovery cadence, streaming/pool budgets, materials, and physics settings, with strict `Validate(out string)`. |
| `TerrainDifficultyController` | `HillRacing.Terrain.Generation` | Pure C# evaluator mapping absolute world distance `|worldX|` to smooth `TerrainDifficultySample` values (tier, amplitude, wavelength, bump height, max slope, curvature, recovery blend). |
| `TerrainHeightGenerator` | `HillRacing.Terrain.Generation` | Pure C# deterministic, order-independent height sampler using 64-bit integer sample indices, SplitMix64 lattice noise, smooth macro-segment blending, safe start pad, and analytical slope/curvature bounds. |
| `TerrainMeshBuilder` | `HillRacing.Terrain.Rendering` | Populates reusable `SoilMesh` vertices, CW front-facing triangles, and integer-shifted seamless world UVs. |
| `GrassMeshBuilder` | `HillRacing.Terrain.Rendering` | Populates reusable normal-aligned `GrassSurface` ribbon with ghost-point boundary normals and clamped miters (`<= 1.45×`). |
| `TerrainColliderBuilder` | `HillRacing.Terrain.Collision` | Populates `EdgeCollider2D`, sets `adjacentStartPoint` / `adjacentEndPoint`, assigns `PM_Ground_Default` and `Ground` layer. |
| `TerrainChunk` | `HillRacing.Terrain.Streaming` | Pooled chunk MonoBehaviour owning reusable dynamic `Mesh` objects (disposed safely in `OnDestroy`), local surface cache, and exact segment interpolation (`TrySampleSurface`). |
| `TerrainChunkPool` | `HillRacing.Terrain.Streaming` | Prewarms inactive chunks, guarantees unique chunk ownership, expands safely on bursts, trims excess inactive chunks above `maxPooledChunks`. |
| `TerrainGenerator` | `HillRacing.Terrain.Streaming` | Initializes config/seed/pool/query service, builds initial terrain synchronously, tracks Stopwatch generation timings, handles same-seed / new-seed reset, and renders Scene View gizmos. |
| `TerrainStreamingController` | `HillRacing.Terrain.Streaming` | Tracks authoritative vehicle transform + velocity look-ahead + camera width to stream ahead, preserve behind, support reverse driving, and safely recycle distant chunks. |
| `ITerrainQueryService` / `TerrainQueryService` | `HillRacing.Terrain.Queries` | Exposes `TryGetHeightAtX`, `TryGetSurfaceNormalAtX`, `TryGetSlopeAtX`, `TryGetSurfaceSampleAtX`, `GetChunkIndexAtX`, `IsTerrainReadyAtX`, `GetSurfacePosition`, and `IsSlopeSuitableForPlacement`. |
| `GameplayTerrainBootstrap` | `HillRacing.Terrain.Streaming` | Deterministic `Gameplay.unity` run coordinator: generates starting terrain first, computes wheel-clearance spawn height from `TerrainQueryService` + `VehicleConfig`, spawns `Vehicle_Jeep`, and coordinates `R` / UI reset. |
| `TerrainDebugOverlay` | `HillRacing.UI.Controls` | Optional throttled (`0.1s`) zero-GC `StringBuilder` HUD displaying seed, world X, chunk stats, height/slope/difficulty, vertex/collider counts, and generation ms. |

---

## 4. `Gameplay.unity` Integration & Initialization Order

`Assets/_Game/Scenes/Gameplay.unity` (GUID `1a2b3c4d5e6f40018a1b2c3d4e5f0016` preserved):
1. `GameplayTerrainBootstrap.Start()` calls `BootstrapRun()`.
2. `TerrainGenerator.Initialize(seed)` prewarms `TerrainChunkPool` (9 chunks) and constructs `TerrainHeightGenerator` + `TerrainQueryService`.
3. `TerrainGenerator.EnsureInitialTerrainReady(0f)` synchronously builds chunks `[-2 .. +5]` (8 active chunks covering `[-80 .. +240]` world units) **before** vehicle creation.
4. `GameplayTerrainBootstrap.ComputeSafeSpawnPosition(...)` queries ground height under center, front wheel, and rear wheel X positions and adds actual `VehicleConfig` wheel reach + `0.18` clearance (`y = 1.08` for the Hill Jeep).
5. `VehicleSpawner.SpawnVehicle()` instantiates `Vehicle_Jeep.prefab` (`spawnOnStart = false` on `VehicleSpawner` so bootstrap controls exact order).
6. `TerrainStreamingController`, `DevelopmentFollowCamera`, `VehicleDebugOverlay`, `TerrainDebugOverlay`, and `VehicleResetController` (`CustomResetHandler`) bind to the active Jeep.

---

## 5. Large-World & Floating-Origin Readiness

- Logical world coordinates (`double startWorldX`, `long globalSampleIndex`) are decoupled from Unity `Transform.position.x` via `TerrainGenerator.WorldOriginOffsetX` and `TerrainChunk.ApplyWorldOriginShift(double deltaX)`.
- Both `TerrainMeshBuilder` and `GrassMeshBuilder` subtract integer tile origins (`Math.Floor(chunkStartX * tileX)`) per chunk so UV floats stay small and jitter-free at distances exceeding tens of thousands of meters.
- Future phases can activate a floating-origin threshold (e.g., shift `-5000` units whenever `player.x > 5000`) by shifting `worldOriginOffsetX`, all active chunks (`ApplyWorldOriginShift`), the vehicle chassis + wheels, and the camera simultaneously without altering deterministic height sampling.
