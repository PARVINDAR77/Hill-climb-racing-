# Performance & Optimization Report — Hill Climb Race

**Last Updated:** 2026-12-05

---

## 1. System Purpose
Document the implemented mobile performance architecture targeting 60 FPS on modern Android/iOS devices (with a configurable 30 FPS fallback via `QualityConfig_Default.asset` / `QualitySettingsController.cs`) and transparently distinguish architectural optimizations from unmeasured runtime profiler benchmarks.

## 2. Implemented Optimization Architecture

| Optimization Area | Implementation | Status |
|---|---|---|
| **Terrain Chunk Pooling & Streaming** | `TerrainChunkPool` pre-allocates & recycles `TerrainChunk` meshes and `EdgeCollider2D` instances; zero per-chunk Instantiate/Destroy churn during endless runs. | **Implemented** |
| **Collectible Object Pooling** | `CollectiblePool` recycles `CoinCollectible` and `FuelCollectible` triggers and clears delegates in `ResetForPool()`. | **Implemented** |
| **VFX & Environment Pooling** | `ParticlePool` (with quality-tier budget scaling via `QualityConfig`) and `EnvironmentObjectPool` avoid runtime VFX/decoration allocations. | **Implemented** |
| **Audio Voice Pooling** | `AudioManager` / `SoundEffectPlayer` use a fixed pool (`10` voices in `AudioConfig_Default.asset`) and reuse a single looping `AudioSource` in `EngineAudioController` (never restarts audio every frame). | **Implemented** |
| **Event-Driven HUD & Zero Hot-Loop Lookups** | `GameplayHUD`, `FuelBarUI`, `CoinCounterUI`, `DistanceDisplayUI`, and `StuntToastUI` update on events; zero `FindObjectOfType`, `GameObject.Find`, or LINQ allocations in `Update`/`FixedUpdate`. | **Implemented** |
| **Floating Origin Support** | `TerrainGenerator` shifts world coordinates safely on ultra-long runs (`DistanceTracker`, `GameplayCameraController`, and `CollectibleSpawner` subscribe cleanly) to preserve 32-bit float precision. | **Implemented** |
| **Mobile Texture & Build Settings** | ASTC mobile texture overrides, `100` PPU standard, IL2CPP ARM64, configurable `60 / 30 FPS` target via `QualitySettingsController`. | **Implemented** |

## 3. Profiling Evidence & Honest Status
- **Live Unity Profiler Capture (CPU ms, GPU ms, GC Alloc/frame, Draw Calls, Batches, Memory MB):** **NOT VERIFIED** — Unity Editor holds `Temp/UnityLockfile` so automated profiling could not be executed from CLI. No synthetic FPS or memory numbers are claimed.

## 4. Profiling Instructions in Unity Editor
1. Build a Development Android APK (`Tools → Hill Racing → Build → Android Development APK`) with **Autoconnect Profiler** enabled, OR open **Window → Analysis → Profiler** in Play Mode.
2. Record 60 seconds of active driving across `Countryside` and `Highway` including chunk transitions, coin rows, jumps, and particle bursts.
3. Verify:
   - `GC.Alloc` stays near `0 B` during steady driving frames.
   - `FixedUpdate.Physics2D` remains well under `2 ms` on mid-range ARM64 devices.
   - Frame time stays `<= 16.6 ms` (60 FPS) on High/Medium quality or `<= 33.3 ms` on 30 FPS fallback.

## 5. Known Limitations
- Sprites currently use per-asset PNG imports with mobile ASTC platform overrides; SpriteAtlas packing can be added as an optional follow-up if Unity Frame Debugger shows high UI/collectible batch counts on low-end GPUs.
