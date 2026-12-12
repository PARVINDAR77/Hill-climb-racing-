# Terrain Collisions & Chunk Seam Handling — Hill Climb Race

**Primary Scripts:** `TerrainColliderBuilder.cs`, `TerrainChunk.cs`, `TerrainQueryService.cs`  
**Physics Material:** `Assets/_Game/PhysicsMaterials/PM_Ground_Default.physicsMaterial2D` (`friction = 0.9`, `bounciness = 0.0`, reused from Phase 3)

---

## 1. Collider Architecture

Each `TerrainChunk` owns a single static `EdgeCollider2D` on its `GroundCollider` child GameObject:

- **Physics Layer:** `Ground (6)` (collides with `VehicleBody (7)`, `VehicleWheel (8)`, and `Driver (9)`; ignores `Ground (6)`, `Collectible (10)`, `Hazard (11)`, and `Trigger (12)` per `LAYERS_AND_COLLISIONS.md`).
- **Body Type:** Static collider (no unnecessary dynamic `Rigidbody2D`, `isTrigger = false`).
- **1:1 Visual Parity:** By default `colliderSimplificationTolerance = 0f`, copying the exact `161` surface points (`0.25`-unit spacing) that form the top vertices of `SoilMesh` and center line of `GrassSurface`. Optional perpendicular-deviation simplification is supported if profiling ever calls for fewer edges while strictly preserving exact start/end chunk boundary points.
- **No Collider on Decorative Grass:** `GrassSurface` has no collider and never interferes with wheel contacts.

---

## 2. Seamless Chunk Boundary Contact Strategy

Matching endpoint positions alone is NOT sufficient in Box2D — wheels crossing two separate `EdgeCollider2D` components can experience phantom internal-edge impulses if Box2D lacks neighboring edge tangent information.

Phase 4 eliminates boundary snags via three coordinated mechanisms:
1. **Bit-Identical Shared Endpoints:** Chunk `N`'s final point (`globalSampleIndex = (N + 1) * 160`) and Chunk `N + 1`'s first point evaluate the exact same 64-bit integer sample index and IEEE-754 `double worldX`, eliminating any vertical step or horizontal gap.
2. **Ghost Adjacent Vertices (`EdgeCollider2D.useAdjacentStartPoint` / `useAdjacentEndPoint`):**
   - `TerrainColliderBuilder.ApplyToCollider` enables `useAdjacentStartPoint = true` and assigns `adjacentStartPoint` = exact sample `startGlobalSample - 1` (identical to the previous chunk's second-to-last point).
   - Enables `useAdjacentEndPoint = true` and assigns `adjacentEndPoint` = exact sample `endGlobalSample + 1` (identical to the next chunk's second point).
   - Box2D uses these ghost points to reject internal boundary corner normals so `CircleCollider2D` tires glide smoothly across chunk boundaries in both forward and reverse directions at low or high speeds.
3. **Activation Ordering:** `TerrainChunk.Build()` keeps the chunk GameObject inactive until all meshes and `EdgeCollider2D.points` + ghost vertices are finalized, and `ResetForPool()` clears/disables the collider before deactivation.

---

## 3. Physics Surface Foundation for Future Biomes

`TerrainConfig.SurfaceType` (`CountrysideGrassDirt`, `Dirt`, `Sand`, `Snow`, `Ice`, `Asphalt`, `Rock`) and `TerrainConfig.GroundPhysicsMaterial` allow future Phase 13 stages to assign biome-specific `PhysicsMaterial2D` friction/bounciness assets (e.g., low-friction `PM_Ice` or high-grip `PM_Asphalt`) without modifying any terrain or vehicle physics script.
