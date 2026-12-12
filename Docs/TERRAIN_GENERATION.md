# Terrain Generation System — Hill Climb Race

**Last Updated:** 2026-12-05

---

## 1. System Purpose
Generate continuous, deterministic, seeded 2D side-scrolling hill racing terrain ahead of the vehicle with progressive Easy → Medium → Hard difficulty, seamless chunk joins, pooled meshes and `EdgeCollider2D` physics surfaces, and unique per-stage biome visuals.

## 2. Architecture
- **Height Synthesis (`TerrainHeightGenerator` + `TerrainDifficultyController`):** Uses a flat `4.5 m` launch pad transitioning smoothly into fixed-octave multi-layer hill synthesis (mega climbs, macro hills, primary rollers, surface bumps) plus deterministic `JumpOpportunity` kickers and catch valleys.
- **Difficulty Progression (`maxDifficultyDistanceMeters: 850–950 m`):**
  - **Easy Zone (`0–150 m`):** Smooth rolling starter hills (`+2.6 m → -3.3 m → +3.7 m`) with an inviting starter jump.
  - **Medium Zone (`150–420 m`):** Taller hills, deeper valleys, steeper climbs, and launch ramps (`MEDIUM TERRAIN!` banner).
  - **Hard Zone (`420–900 m+`):** Demanding climbs, steep crests, technical rhythm bumps, and big air ramps (`HARD TERRAIN!` banner).
- **Streaming & Pooling (`TerrainGenerator` + `TerrainStreamingController` + `TerrainChunkPool`):** Generates chunks ahead of the vehicle (`chunksAhead`) and recycles chunks behind (`chunksBehind`) with zero per-frame allocations and floating-origin shifting support.
- **Seamless Continuity:** Adjacent chunks share exact mathematical endpoint `(x, y)` coordinates and derivative slopes; `TerrainColliderBuilder` constructs continuous `EdgeCollider2D` strips with matching edge points and biome-specific `PhysicsMaterial2D`.

## 3. Script Responsibilities
- `Assets/_Game/Scripts/Terrain/Streaming/GameplayTerrainBootstrap.cs` — Applies selected `StageConfig`, `VehicleConfig`, and `VehicleRuntimeStats`, instantiates the active biome environment prefab, initializes terrain, spawns the vehicle, and wires camera & HUD.
- `Assets/_Game/Scripts/Terrain/Streaming/TerrainGenerator.cs` — Coordinates chunk generation, chunk recycling, world origin shifting, and `ChunkGenerated`/`ChunkRecycled` events.
- `Assets/_Game/Scripts/Terrain/Generation/TerrainHeightGenerator.cs` & `TerrainDifficultyController.cs` — Deterministic seeded height, slope, normal, and difficulty evaluation.
- `Assets/_Game/Scripts/Terrain/Rendering/TerrainMeshBuilder.cs` & `GrassMeshBuilder.cs` — Builds world-UV soil fill mesh (`groundDepth: 30`) and top surface cap strip mesh.
- `Assets/_Game/Scripts/Terrain/Collision/TerrainColliderBuilder.cs` — Populates `EdgeCollider2D` points and assigns the stage surface `PhysicsMaterial2D`.
- `Assets/_Game/Scripts/Terrain/Queries/TerrainQueryService.cs` — O(1) deterministic height/slope/normal queries used by camera bounds, collectible spawner, and environment decorations.

## 4. Dependencies & Configured Stages (`6` Unique Biomes)
Every stage under `Assets/_Game/ScriptableObjects/Stages/` has its own dedicated Soil & Cap URP materials (`MAT_*_Soil.mat`, `MAT_*_Cap.mat`), surface `PhysicsMaterial2D`, gravity, and environment prefab:
1. **Countryside (`Stage_Countryside`):** `-9.81 m/s²`, lush green grass & layered brown soil (`MAT_Countryside_Soil/Grass`).
2. **Desert Dunes (`Stage_Desert`):** `-9.81 m/s²`, golden sand dunes & sandstone strata (`MAT_Desert_Soil/Cap`).
3. **Arctic Ridge (`Stage_Arctic`):** `-9.81 m/s²`, icy snow cap & glacial slate, low-friction ice material (`MAT_Arctic_Soil/Cap`).
4. **Lunar Crater (`Stage_Moon`):** `-2.40 m/s²` low gravity, grey moon regolith & basalt, zero clouds (`MAT_Moon_Soil/Cap`).
5. **Mountain Highway (`Stage_Highway`):** `-9.81 m/s²`, asphalt road strip & concrete viaduct (`MAT_Highway_Soil/Cap`).
6. **Crystal Cave (`Stage_Cave`):** `-9.81 m/s²`, glowing mineral cap & purple cavern strata, zero clouds (`MAT_Cave_Soil/Cap`).

## 5. Scene Setup & Inspector Configuration
- `TerrainChunk.prefab` (`Layer 6: Ground`, `Sorting Layer: Terrain`) contains `MeshFilter`/`MeshRenderer` for soil, child `GrassCap` renderer, and `EdgeCollider2D`.
- Configure chunk width, sample spacing, amplitude curves, slope caps, and materials inside `Terrain_*_Default.asset`.

## 6. Integration Instructions
- Use `Tools → Hill Racing → Create Stage` to generate a new `StageConfig` + `TerrainConfig` + `EnvironmentConfig` set, assign unique Soil & Cap materials, and add to `ContentCatalog.asset`.

## 7. Testing Instructions
- EditMode: `TerrainConfigTests`, `TerrainHeightGeneratorTests`, `TerrainMeshAndColliderTests`, `Phase4ValidationTests`.
- PlayMode: `TerrainStreamingPlayModeTests`.
- Editor validator `Phase6To15Validators` automatically verifies every stage uses unique terrain materials (catching `BUG-013`-class regressions).

## 8. Known Limitations
- Handcrafted terrain templates are supported architecturally via deterministic segment overrides (`JumpOpportunity` features), though a visual spline-based handcrafted segment editor window is not included in v1.0.
