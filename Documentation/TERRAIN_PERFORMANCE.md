# Terrain Performance, Memory & Profiling — Hill Climb Race

**Phase:** Phase 4 — Procedural Endless Terrain Generation  
**Target:** Smooth 60 FPS on Android & desktop  
**Profiling Status:** Runtime Unity Profiler & Android device measurements are **NOT VERIFIED** / **BLOCKED** (interactive Unity Editor holds `Temp/UnityLockfile`; Android Build Support/SDK/NDK/OpenJDK are not installed). Static design budgets and allocation hygiene are documented honestly below.

---

## 1. Per-Chunk Geometry & Memory Budget (Design Calculations)

With baseline `Terrain_Countryside_Default.asset` (`chunkLength = 40`, `sampleSpacing = 0.25` -> `161` surface points per chunk):

| Resource | Per Active Chunk | 8 Active Chunks (Baseline Window) | 11 Active Chunks (High-Speed Look-Ahead) |
|---|---:|---:|---:|
| Surface Samples | `161` `Vector2` (`1.29 KB`) | `1,288` (`~10.3 KB`) | `1,771` (`~14.2 KB`) |
| `SoilMesh` Geometry | `322` verts / `320` tris | `2,576` verts / `2,560` tris | `3,542` verts / `3,520` tris |
| `GrassSurface` Geometry | `322` verts / `320` tris | `2,576` verts / `2,560` tris | `3,542` verts / `3,520` tris |
| `EdgeCollider2D` Points | `161` points + `2` adjacent ghost points | `1,288` points | `1,771` points |
| Shared Materials | `2` (`MAT_Countryside_Soil`, `MAT_Countryside_Grass`) | `2` (zero per-chunk instances) | `2` (zero per-chunk instances) |
| Potential Draw Calls (Unbatched Worst Case) | `2` (1 Opaque Soil + 1 Transparent Grass) | `<= 16` (only ~2–3 visible in camera frustum!) | `<= 6` visible in frustum |

---

## 2. Implemented Mobile Optimization Techniques

- **Zero Per-Frame Container Allocations:** `TerrainStreamingController` reuses `recycleScratch` and `missingScratch`; `TerrainGenerator` reuses `clearScratch`; `TerrainDebugOverlay` reuses a preallocated `StringBuilder(512)` throttled to `0.1s`.
- **Reusable Dynamic Mesh & Collider Buffers:** `TerrainChunk` allocates `TerrainSoilMesh` and `TerrainGrassMesh` once (`MarkDynamic()`), reuses `TerrainMeshBuffers` arrays and `colliderPointBuffer` on every recycle, and checks `targetMesh.GetIndexCount(0)` before re-uploading triangle indices (avoiding `Mesh.triangles` getter GC allocations).
- **Zero Per-Chunk Material Instancing:** Always assigns `sharedMaterial` (`MAT_Countryside_Soil`, `MAT_Countryside_Grass`) and disables shadow casting, shadow receiving, light probes, and reflection probes on all terrain `MeshRenderer`s.
- **Opaque Soil Fill:** `MAT_Countryside_Soil` uses Opaque `Universal Render Pipeline/Unlit` (`_ZWrite: 1`, no alpha blending) to minimize mobile fragment overdraw over the bottom half of the screen.
- **Frame-Budgeted Non-Urgent Streaming:** Distant look-ahead chunks cap at `maxChunksPerFrame = 2` while urgent chunks within `±2` of the vehicle build synchronously before arrival.
- **Leak-Free Native Disposal:** `TerrainChunk.OnDestroy()` explicitly destroys runtime-created `soilMesh` and `grassMesh`.
- **No Unjustified Complexity:** Kept single-threaded on Unity's main thread without Jobs/Burst/Addressables until real profiling proves a need.

---

## 3. Runtime Profiling Results (Honest Status)

| Measurement | Desktop Unity Editor | Android Mobile Device | Notes |
|---|---|---|---|
| Average chunk generation time (`TerrainGenerator.AverageGenerationMs`) | **NOT VERIFIED** | **BLOCKED** | Built-in `Stopwatch` instrumentation visible live in `TerrainDebugOverlay` |
| Max observed chunk generation time (`TerrainGenerator.MaxGenerationMs`) | **NOT VERIFIED** | **BLOCKED** | Visible live in `TerrainDebugOverlay` |
| Main-thread generation spikes & GC allocations | **NOT VERIFIED** | **BLOCKED** | Inspect in Unity Profiler (`CPU Usage` + `GC.Alloc`) while driving `Gameplay.unity` |
| Steady-state active & pooled chunk counts | **NOT VERIFIED** | **BLOCKED** | Verified structurally in `TerrainStreamingPlayModeTests` (pending Unity Test Runner execution) |
| Draw calls, mesh/collider memory & 60 FPS stability | **NOT VERIFIED** | **BLOCKED** | Android Build Support, SDK, NDK, and OpenJDK not installed via Unity Hub |
