# Camera & Environment Performance — Hill Climb Race

**Phase:** Phase 5 — Advanced Camera System & Multilayer Parallax Environment  
**Target:** Smooth 60 FPS on Android & desktop  
**Profiling Status:** Unity Profiler & Android device measurements are **NOT VERIFIED** / **BLOCKED** (interactive Unity Editor holds `Temp/UnityLockfile`; Android Build Support/SDK/NDK/OpenJDK not installed). Static design budgets and mobile optimizations are documented honestly below.

---

## 1. Active Object & Rendering Budget (Design Calculations)

| Subsystem | Typical Active Objects (16:9 @ Zoom 5.5) | Worst-Case Active Objects (21:9 @ Zoom 7.5) | Physics Components | Per-Object `Update()` Scripts |
|---|---:|---:|---:|---:|
| Sky | `1` sprite | `1` sprite | `0` | `0` |
| Clouds (`CloudController`) | `7` sprites | `7` sprites | `0` | `0` (shared loop) |
| Repeating Scenery (`DistantMountains`, `FarHills`, `NearHills`) | `6–9` sprites (`2–3` per layer) | `9–12` sprites (`3–4` per layer) | `0` | `0` (lockstep via `ParallaxController`) |
| Background Vegetation (`VegetationController`) | `~8–12` trees/bushes | `~12–16` trees/bushes | `0` | `0` (shared sway loop) |
| Terrain Decorations (`TerrainDecorationSpawner`) | `~25–35` across 8 active chunks | `~35–48` across 10 active chunks | `0` | `0` (shared sway loop) |
| **Total Environment Sprites** | **`~47–64`** | **`~64–84`** | **`0`** | **`0` per-prop MonoBehaviours** |

---

## 2. Implemented Mobile Optimization Practices

- **Single Lockstep Update:** `GameplayCameraController.LateUpdate()` fires `CameraUpdated`, driving all background layers once per frame after final camera positioning — zero redundant `Update()` loops per cloud, tile, tree, or flower.
- **Pooling Everywhere:** `BackgroundTileRepeater` pools `SpriteRenderer` tiles; `CloudController` reuses a fixed pool of 7 clouds; `VegetationController` and `TerrainDecorationSpawner` share `EnvironmentObjectPool` with capped retained sizes (`96`).
- **Zero Per-Frame Container Allocations:** All repeaters and spawners reuse preallocated `recycleScratch` lists; `CameraEnvironmentDebugOverlay` uses a throttled (`0.1s`) preallocated `StringBuilder(384)`.
- **Zero Lighting / Shadow / Post-Processing Cost:** Camera disables shadows (`m_RenderShadows: 0`), HDR (`m_HDR: 0`), MSAA (`m_AllowMSAA: 0`), and post-processing (`m_RenderPostProcessing: 0`); all background `SpriteRenderer`s share `Sprites-Default` with zero shadow casting/receiving.
- **Compressed Mobile VRAM:** All 16 countryside sprites configure Android/iOS overrides to **ASTC 6×6** with capped max texture sizes (`1024` for ridge tiles/sky, `512` for clouds/trees, `256`/`128` for bushes/decorations).

---

## 3. Runtime Profiling Status (Honest Reporting)

| Metric | Desktop Unity Editor | Android Hardware | Notes |
|---|---|---|---|
| Average FPS & frame-time spikes | **NOT VERIFIED** | **BLOCKED** | Measure via Unity Profiler in `Gameplay.unity` |
| Camera & Environment `LateUpdate` CPU ms | **NOT VERIFIED** | **BLOCKED** | Profile `GameplayCameraController.LateUpdate` |
| Draw calls, sprite batches, texture memory & GC.Alloc | **NOT VERIFIED** | **BLOCKED** | Inspect Unity Frame Debugger & Profiler |
| Comparison vs. Phase 4 baseline | **NOT VERIFIED** | **BLOCKED** | No live Phase 4 runtime baseline captured yet |
