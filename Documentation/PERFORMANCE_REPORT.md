# Performance Optimization & Profiling Report — Hill Climb Race

**Last Updated:** 2026-12-04  
**Unity Version:** `6000.6.12f1` (URP `17.6.0`)

> **Honest Measurement Disclosure:** Runtime Unity Profiler frame times, draw-call batch counts, GC allocation traces, and physical Android FPS telemetry are currently **`NOT VERIFIED`** (blocked by active `Temp/UnityLockfile` and missing Android Build Support/device). This report strictly separates **Design Targets & Implemented Optimizations** from **Measured Runtime Values**.

---

## 1. Performance Targets vs. Measured Status

| Metric | Target (Mobile Primary) | Measured (Unity Editor) | Measured (Android Device) |
|---|---|---|---|
| Frame Rate | `60 FPS` (`30 FPS` Low-Tier Fallback) | `NOT VERIFIED` | `BLOCKED` |
| Main Thread Frame Budget | `<= 16.6 ms` (`<= 8 ms` gameplay scripts) | `NOT VERIFIED` | `BLOCKED` |
| Terrain Chunk Generation Time | `<= 2.0 ms` per chunk | `NOT VERIFIED` | `BLOCKED` |
| Steady-State Per-Frame GC Allocation | `0 B` in core driving/camera/parallax/HUD loops | `NOT VERIFIED` (Static Zero-GC Audit `PASS`) | `BLOCKED` |
| Active Terrain Chunks | Bounded `8–11` pooled chunks | `NOT VERIFIED` (Pool capped at `16`) | `BLOCKED` |
| Active Particles | Bounded `<= 72` pooled sprites (`0.40×` on Low) | `NOT VERIFIED` (Pool capped at `72`) | `BLOCKED` |
| Active Collectibles | Bounded per-chunk pools (`max 128` coins, `16` fuel) | `NOT VERIFIED` | `BLOCKED` |

---

## 2. Implemented Mobile Optimization Architecture (Static Code Audit: `PASS`)

1. **Zero-Allocation Hot Loops:**
   - Terrain chunk generation (`TerrainMeshBuilder`, `GrassMeshBuilder`, `TerrainColliderBuilder`) reuses preallocated `TerrainMeshBuffers` and vertex/collider arrays per pooled `TerrainChunk`.
   - Streaming & recycling (`TerrainStreamingController`, `TerrainDecorationSpawner`, `CollectibleSpawner`) reuse preallocated scratch lists (`capacity = 16`).
   - HUD widgets (`CoinCounterUI`, `DistanceDisplayUI`) dirty-check integer totals so strings (`"123 m"`, `"1,250"`) allocate **only** when the integer value actually changes — zero per-frame string churn.
2. **Comprehensive Object Pooling (Zero Runtime `Instantiate`/`Destroy` During Driving):**
   - `TerrainChunkPool` (9 prewarmed, max 16, clean native `Mesh` disposal on destroy).
   - `EnvironmentObjectPool` (clouds, background vegetation, terrain decorations).
   - `CollectiblePool` (48 prewarmed coins, 6 prewarmed fuel cans).
   - `ParticlePool` (up to 72 pooled 2D sprites scaled by `QualityConfig`).
   - `SoundEffectPlayer` (10 pooled `AudioSource` voices).
3. **URP Depth & Fill-Rate Optimization:**
   - Background parallax layers sit strictly behind Opaque `SoilMesh` (`Z = 0.2`, `ZWrite On`), enabling hardware depth rejection of sky/hill pixels hidden beneath terrain.
   - `QualitySettingsController` + `QualityConfig_Default.asset` allows players to switch `Low / Medium / High` graphics and `30 / 60` target FPS in `SettingsUI`.
4. **Texture & Audio Memory Discipline:**
   - All 150 PNG sprites/textures have Android/iOS **ASTC 6×6** mobile overrides configured, mipmaps disabled for 2D sprites, and capped max sizes (`128`–`2048`).
   - All 4 Music loops use `loadType = 2 (Streaming)`; short SFX & engine loops use `loadType = 0 (DecompressOnLoad)` mono `22050 Hz` PCM.
5. **Save I/O Safety:**
   - `SaveManager.SaveNow()` triggers strictly on discrete milestones (run end, purchase, upgrade, settings change, app pause/quit) — never inside `Update()`.
6. **Runtime Material Non-Leakage:**
   - `VehicleSuspension` caches a single runtime `PhysicsMaterial2D` only when tire upgrade multiplier `!= 1.0` and destroys it cleanly in `OnDestroy()`.

---

## 3. Recommended Profiling Checklist (Run in Unity Editor)

1. Open `Window → Analysis → Profiler` (CPU, Memory, Rendering, Audio, Physics2D modules).
2. Play `Assets/_Game/Scenes/Gameplay.unity` across `Countryside`, `Desert`, and `Moon` for `>= 2` minutes of continuous driving + jumps + flips + coin/fuel pickups.
3. Confirm zero upward memory sawtooth across chunk recycling, zero spikes on coin/fuel collection, and `<= 2.0 ms` chunk build times in `TerrainDebugOverlay`.
4. Record actual measured values back into Section 1 of this document.
