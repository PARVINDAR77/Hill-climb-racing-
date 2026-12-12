# Hill Climb Race — 2D Physics Hill Racing Game

A modular, offline-first 2D side-scrolling physics hill racing game built in Unity, inspired by classic hill racing gameplay with original artwork, branding, audio, and C# source code.

## Project Snapshot

| Property | Value |
|---|---|
| Engine | Unity `6000.6.12f1 (ab2f669eaf9f)` |
| Render Pipeline | Universal Render Pipeline (URP) `17.6.0` |
| Language | C# (.NET Standard 2.1) |
| Primary Target Platform | Android (Landscape, 1920 × 1080 reference, 60 FPS target) |
| Secondary Target Platform | iOS (Landscape) |
| Development Platform | Windows |
| Gameplay Mode | Offline-first |
| Current Phase | **Phases 1–15 Complete Implementation Pass (Awaiting Unity Editor QA & Android Toolchain Build)** |

## Current Status

- **Phase 1 (Foundation):** Audited Unity `6000.6.12f1` URP project, established `Assets/_Game/` hierarchy, configured landscape 1920×1080 settings, physics/sorting layers, 2D collision matrix, core `AppBootstrapper`/`AppServices`/`GameConfig`, scenes (`Bootstrap`, `MainMenu`, `Gameplay`), and smoke tests.
- **Phase 2 (Splash & Loading Screen):** Implemented studio splash screen, 14-layer animated 2D cartoon loading screen with separated Jeep & driver presentation prefab, 24 original procedural PNG sprites, real `SceneManager.LoadSceneAsync` loading with weighted monotonic progress, safe-area responsive UI, rotating tips, error recovery modal, and EditMode/PlayMode test suites.
- **Phase 3 (Vehicle Physics & Playable Prototype):** Implemented reusable `Vehicle_Jeep.prefab` (non-nested sibling rigidbodies, dual `WheelJoint2D` suspension, dynamic struts, separated driver visuals), `VehicleConfig`, 3 `PhysicsMaterial2D` assets, 11 sprites, unified New Input System keyboard + multi-touch controls (`VehicleControls.prefab`), temporary test track (`VehiclePhysicsTest.unity`), validator, and 33 automated tests.
- **Phase 4 (Procedural Endless Terrain):** Implemented custom procedural mesh (`SoilMesh` + `GrassSurface`) with ghost-point static `EdgeCollider2D` per pooled `TerrainChunk.prefab`, deterministic 64-bit SplitMix64 height/segment generation (`Terrain_Countryside_Default.asset`), distance-based difficulty progression with periodic recovery sections, seamless countryside soil & grass textures + URP Unlit materials, dynamic forward/reverse chunk streaming, `ITerrainQueryService`, safe Jeep spawn & restart integration in `Gameplay.unity`, `TerrainGenerationTest.unity`, validator, and 23 automated tests.
- **Phase 5 (Advanced Camera & Multilayer Parallax Environment):** Implemented lightweight orthographic `GameplayCameraController` (Option A — smooth damping, horizontal velocity look-ahead, dynamic speed & airborne height zoom, terrain-aware hill/landing framing, multi-aspect compatibility, zero Cinemachine coupling), full multilayer cartoon countryside environment (`Sky`, 4 drifting `Clouds`, seamless `DistantMountains`, `FarHills`, `NearHills`, pooled mid-background vegetation, and deterministic pooled `TerrainDecorationSpawner` synced to `TerrainChunk` lifecycle), 16 original PNG sprites, `Camera_Countryside_Default.asset`, `Environment_Countryside_Default.asset`, `GameplayCamera.prefab`, `Environment_Countryside.prefab`, updated `Gameplay.unity`, `Phase5CameraEnvironmentValidator`, and 15 new automated tests (**85 EditMode + 17 PlayMode = 102 tests total**). All **102 C# scripts** across all **4 assemblies** compile with **0 errors and 0 warnings** via Unity's bundled Roslyn compiler.

- **Phases 6–15 (Complete Integrated Game):** Implemented full core gameplay loop (`GameplayController`, `GameplayStateMachine`, coins `5/25/100/500`, reachable fuel cans, monotonic distance tracking), spring-damped driver + unwrapped front/back flip & airtime stunts + fair crash/Game Over system, complete responsive landscape Gameplay HUD / Pause / Game Over UI, complete `MainMenu.unity` (Home, 10-Vehicle Selection, 6-Stage Selection, Garage Upgrades, Settings with Reset confirmation), 10 distinct vehicles + 4×10 non-mutating upgrades (AWD unlock at Lv 5+), 6 biome stages (`Countryside`, `Desert`, `Arctic`, `Moon` low-gravity, `Highway`, `Cave`), atomic `.tmp`/`.bak` JSON save system (`Schema v1`) + overflow-safe economy, 21 original procedural WAV clips + dynamic engine audio + pooled VFX scaled by `QualityConfig`, **122 automated tests** (`102` EditMode + `20` PlayMode), `Phase6To15Validators`, and `BuildAutomation.cs`. All **167 C# scripts** across all **4 assemblies** compile with **0 errors and 0 warnings**, and all **97 Unity YAML assets** pass referential integrity checks (`0` errors).

> **Important Honest Verification Note:** Interactive Unity Editor Play Mode QA, Unity Test Runner (`102`/`20`), Unity Profiler measurements, and Windows Development Build generation remain **`NOT VERIFIED`** (`Temp/UnityLockfile` held by active Editor). Android APK/AAB builds & device tests remain **`BLOCKED`** pending Android Build Support (SDK/NDK/OpenJDK) installation via Unity Hub and release keystore configuration. See [Documentation/FINAL_IMPLEMENTATION_REPORT.md](Documentation/FINAL_IMPLEMENTATION_REPORT.md).

## Getting Started (Unity Editor)

1. Refresh (`Ctrl + R`) or reopen the project in **Unity `6000.6.12f1`** and verify 0 Console errors.
2. Run **Tools → Hill Racing → Validate Full Game (Phases 1-15)** to validate the complete project end-to-end.
3. Open **Window → General → Test Runner** and run **EditMode (`102` tests)** and **PlayMode (`20` tests)**.
4. Open `Assets/_Game/Scenes/Bootstrap.unity` and press **Play** to experience the complete loop (`Splash → Loading → Main Menu → Vehicles/Stages/Garage/Settings → Gameplay → Drive/Flips/Coins/Fuel/Crash → Game Over → Retry/Garage`).
5. Build via **Tools → Hill Racing → Build → Windows Development Build** (or Android APK/AAB after installing Android Build Support via Unity Hub).

## Documentation Index

- [AGENTS.md](AGENTS.md) — Persistent engineering rules for all future AI agents and contributors
- [Documentation/FINAL_IMPLEMENTATION_REPORT.md](Documentation/FINAL_IMPLEMENTATION_REPORT.md) — Complete 41-section master delivery & verification report
- [Documentation/PROGRESS.md](Documentation/PROGRESS.md) — Live Phases 1–15 progress tracker
- [Documentation/REFERENCE_GAME_ANALYSIS.md](Documentation/REFERENCE_GAME_ANALYSIS.md) — Public functional/visual reference analysis
- [Documentation/GAMEPLAY_SYSTEM.md](Documentation/GAMEPLAY_SYSTEM.md) | [COLLECTIBLE_SYSTEM.md](Documentation/COLLECTIBLE_SYSTEM.md) | [FUEL_SYSTEM.md](Documentation/FUEL_SYSTEM.md) | [STUNT_SYSTEM.md](Documentation/STUNT_SYSTEM.md)
- [Documentation/UPGRADE_SYSTEM.md](Documentation/UPGRADE_SYSTEM.md) | [ECONOMY.md](Documentation/ECONOMY.md) | [SAVE_SYSTEM.md](Documentation/SAVE_SYSTEM.md) | [AUDIO_SYSTEM.md](Documentation/AUDIO_SYSTEM.md)
- [Documentation/BUG_TRACKER.md](Documentation/BUG_TRACKER.md) | [PERFORMANCE_REPORT.md](Documentation/PERFORMANCE_REPORT.md) | [BUILD_GUIDE.md](Documentation/BUILD_GUIDE.md) | [ANDROID_RELEASE_GUIDE.md](Documentation/ANDROID_RELEASE_GUIDE.md) | [ASSET_LICENSES.md](Documentation/ASSET_LICENSES.md) | [KNOWN_LIMITATIONS.md](Documentation/KNOWN_LIMITATIONS.md)
- Phase Reports: [P01](Documentation/PHASE_01_REPORT.md) · [P02](Documentation/PHASE_02_REPORT.md) · [P03](Documentation/PHASE_03_REPORT.md) · [P04](Documentation/PHASE_04_REPORT.md) · [P05](Documentation/PHASE_05_REPORT.md) · [P06](Documentation/PHASE_06_REPORT.md) · [P07](Documentation/PHASE_07_REPORT.md) · [P08](Documentation/PHASE_08_REPORT.md) · [P09](Documentation/PHASE_09_REPORT.md) · [P10](Documentation/PHASE_10_REPORT.md) · [P11](Documentation/PHASE_11_REPORT.md) · [P12](Documentation/PHASE_12_REPORT.md) · [P13](Documentation/PHASE_13_REPORT.md) · [P14](Documentation/PHASE_14_REPORT.md) · [P15](Documentation/PHASE_15_REPORT.md)
- [Documentation/PHASE_05_REPORT.md](Documentation/PHASE_05_REPORT.md) — Phase 5 completion report, verification matrix, and manual checks
- [Documentation/CAMERA_ARCHITECTURE.md](Documentation/CAMERA_ARCHITECTURE.md) — Selected custom orthographic camera architecture (`GameplayCameraController`) & prefabs
- [Documentation/CAMERA_TRACKING.md](Documentation/CAMERA_TRACKING.md) — Vehicle framing, soft dead zone, velocity look-ahead & terrain-aware vertical offsets
- [Documentation/CAMERA_ZOOM.md](Documentation/CAMERA_ZOOM.md) — Dynamic speed & airborne zoom formulas, bounds & terrain streaming coordination
- [Documentation/PARALLAX_SYSTEM.md](Documentation/PARALLAX_SYSTEM.md) — Displacement-based multilayer parallax math, seamless tiling & cloud/vegetation recycling
- [Documentation/ENVIRONMENT_ARCHITECTURE.md](Documentation/ENVIRONMENT_ARCHITECTURE.md) — `EnvironmentController`, Z-depth / sorting order, pooled `TerrainDecorationSpawner` & lifecycle
- [Documentation/ENVIRONMENT_ART_GUIDELINES.md](Documentation/ENVIRONMENT_ART_GUIDELINES.md) — Countryside cartoon art direction, atmospheric perspective & foreground/background contrast
- [Documentation/BACKGROUND_ASSET_INVENTORY.md](Documentation/BACKGROUND_ASSET_INVENTORY.md) — Complete Phase 5 countryside sprite inventory, GUIDs, pivots & mobile import specs
- [Documentation/SCREEN_COMPATIBILITY.md](Documentation/SCREEN_COMPATIBILITY.md) — Multi-aspect camera/background coverage (`4:3` to `21:9`) & safe-area pedal clearance
- [Documentation/ENVIRONMENT_PERFORMANCE.md](Documentation/ENVIRONMENT_PERFORMANCE.md) — Draw calls, overdraw, Z-depth occlusion, zero-GC pooling & profiling status
- [Documentation/PHASE_04_REPORT.md](Documentation/PHASE_04_REPORT.md) — Phase 4 completion report, verification matrix, and manual checks
- [Documentation/TERRAIN_ARCHITECTURE.md](Documentation/TERRAIN_ARCHITECTURE.md) — Selected procedural mesh + `EdgeCollider2D` architecture & `TerrainChunk.prefab`
- [Documentation/TERRAIN_GENERATION.md](Documentation/TERRAIN_GENERATION.md) — Deterministic 64-bit SplitMix64 height, segment & constraint pipeline
- [Documentation/TERRAIN_RENDERING.md](Documentation/TERRAIN_RENDERING.md) — Soil mesh, grass ribbon, textures & URP Unlit materials
- [Documentation/TERRAIN_COLLISIONS.md](Documentation/TERRAIN_COLLISIONS.md) — `EdgeCollider2D` parity & ghost-point seam handling
- [Documentation/TERRAIN_STREAMING.md](Documentation/TERRAIN_STREAMING.md) — Dynamic streaming, chunk pooling, `ITerrainQueryService` & spawn/reset
- [Documentation/TERRAIN_DIFFICULTY.md](Documentation/TERRAIN_DIFFICULTY.md) — Distance-based difficulty tiers & recovery cadence
- [Documentation/TERRAIN_PERFORMANCE.md](Documentation/TERRAIN_PERFORMANCE.md) — Geometry budgets, zero-GC patterns & profiling status
- [Documentation/PHASE_03_REPORT.md](Documentation/PHASE_03_REPORT.md) — Phase 3 completion report, verification matrix, and manual checks
- [Documentation/VEHICLE_ARCHITECTURE.md](Documentation/VEHICLE_ARCHITECTURE.md) — `Vehicle_Jeep.prefab` hierarchy, subsystems, and `FixedUpdate` pipeline
- [Documentation/SUSPENSION_SYSTEM.md](Documentation/SUSPENSION_SYSTEM.md) — `WheelJoint2D` suspension setup, upgrade hooks, and dynamic struts
- [Documentation/VEHICLE_CONTROLS.md](Documentation/VEHICLE_CONTROLS.md) — Unified New Input System keyboard & multi-touch pedal controls
- [Documentation/VEHICLE_TEST_TRACK.md](Documentation/VEHICLE_TEST_TRACK.md) — Temporary 10-section physics evaluation track (`VehiclePhysicsTest.unity`)
- [Documentation/VEHICLE_TUNING.md](Documentation/VEHICLE_TUNING.md) — Baseline physics parameters and live Play Mode tuning guide
- [Documentation/PHASE_02_REPORT.md](Documentation/PHASE_02_REPORT.md) — Phase 2 completion report, verification matrix, and manual checks
- [Documentation/SPLASH_SCREEN.md](Documentation/SPLASH_SCREEN.md) — Studio splash branding, timings, and animations
- [Documentation/LOADING_SCREEN.md](Documentation/LOADING_SCREEN.md) — 14-layer loading screen design, vehicle animation, and responsive safe-area layout
- [Documentation/LOADING_ARCHITECTURE.md](Documentation/LOADING_ARCHITECTURE.md) — Startup coordinator, async scene loading lifecycle, and error recovery
- [Documentation/LOADING_ASSETS.md](Documentation/LOADING_ASSETS.md) — Full Phase 2 sprite inventory, import settings, and licensing
- [Documentation/PROJECT_AUDIT.md](Documentation/PROJECT_AUDIT.md) — Actual audit of the existing Unity project
- [Documentation/PHASE_01_REPORT.md](Documentation/PHASE_01_REPORT.md) — Phase 1 completion report
- [Documentation/ARCHITECTURE.md](Documentation/ARCHITECTURE.md) — Software architecture, dependency flow, and future integration points
- [Documentation/DEPENDENCIES.md](Documentation/DEPENDENCIES.md) — Package and SDK inventory & compatibility
- [Documentation/PROJECT_SETTINGS.md](Documentation/PROJECT_SETTINGS.md) — Display, physics, rendering, and audio conventions
- [Documentation/FOLDER_STRUCTURE.md](Documentation/FOLDER_STRUCTURE.md) — `Assets/_Game/` layout and ownership rules
- [Documentation/LAYERS_AND_COLLISIONS.md](Documentation/LAYERS_AND_COLLISIONS.md) — Physics layers, sorting layers, and 2D collision matrix
- [Documentation/GAME_DESIGN.md](Documentation/GAME_DESIGN.md) — Planned gameplay vision and loop
- [Documentation/IMPLEMENTATION_PLAN.md](Documentation/IMPLEMENTATION_PLAN.md) — 16-phase development roadmap
- [Documentation/TASKS.md](Documentation/TASKS.md) — Phase status tracker
- [Documentation/ART_GUIDELINES.md](Documentation/ART_GUIDELINES.md) — Original 2D art style and import guidelines
- [Documentation/ASSET_INVENTORY.md](Documentation/ASSET_INVENTORY.md) — Planned art, audio, and UI asset checklist
- [Documentation/UI_GUIDELINES.md](Documentation/UI_GUIDELINES.md) — Mobile responsive UI and safe-area conventions
- [Documentation/VEHICLE_PHYSICS.md](Documentation/VEHICLE_PHYSICS.md) — Implemented Phase 3 vehicle physics overview & Phase 7 driver design
- [Documentation/TERRAIN_SYSTEM.md](Documentation/TERRAIN_SYSTEM.md) — Implemented Phase 4 endless countryside terrain overview & future biome hooks
- [Documentation/SAVE_SYSTEM.md](Documentation/SAVE_SYSTEM.md) — Planned local offline progression persistence design
- [Documentation/ECONOMY.md](Documentation/ECONOMY.md) — Planned coins, upgrades, and unlock economy design
- [Documentation/TESTING.md](Documentation/TESTING.md) — Automated and manual test strategy
- [Documentation/CHANGELOG.md](Documentation/CHANGELOG.md) — Chronological change log
