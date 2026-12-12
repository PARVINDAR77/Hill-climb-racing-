# Implementation Plan — Hill Climb Race

**Last Updated:** 2026-12-05

---

## 1. System Purpose
Map the 8-phase Master Prompt implementation sequence to the completed Phases 1–15 project architecture and the Master Prompt audit/gap-closure pass.

## 2. Architecture & Phased Delivery Mapping

| Master Phase | Scope | Project Status | Key Files & Assets |
|---|---|---|---|
| **Phase 1: Audit, Dependencies, Folders, FSM & Scenes** | Unity `6000.6.12f1` audit, URP/Input System alignment, `Assets/_Game/` hierarchy, `GameplayStateMachine` (`Initializing`, `Loading`, `Ready`, `Playing`, `Paused`, `OutOfFuel`, `Crashing`, `GameOver`, `Results`, `Restarting`), `Bootstrap`/`MainMenu`/`Gameplay` scenes | **Implemented & Static-Verified** | `AppBootstrapper.cs`, `AppServices.cs`, `GameplayRunState.cs`, `GameplayStateMachine.cs`, `GameplayController.cs`, `SceneLoaderService.cs` |
| **Phase 2: Vehicle Prefabs, 2D Physics, Suspension & Input** | `10` reusable `Vehicle_*.prefab` assets, `Rigidbody2D` + `WheelJoint2D` + `PhysicsMaterial2D`, `VehicleController`, `VehicleSuspension`, `WheelMotorController`, `AirRotationController`, multi-touch & keyboard input router | **Implemented & Static-Verified** | `VehicleController.cs`, `VehicleSuspension.cs`, `WheelMotorController.cs`, `VehicleDriveLogic.cs`, `VehicleInputRouter.cs`, `PedalButton.cs`, `Vehicle_*.prefab` (10) |
| **Phase 3: Terrain Generation, Colliders, Pooling & Parallax** | Seeded Easy → Medium → Hard hill synthesis, pooled `TerrainChunk` meshes + `EdgeCollider2D`, `6` biome environments with multi-layer parallax & decorations | **Implemented & Static-Verified** | `TerrainGenerator.cs`, `TerrainHeightGenerator.cs`, `TerrainChunkPool.cs`, `TerrainMeshBuilder.cs`, `TerrainColliderBuilder.cs`, `EnvironmentController.cs`, `ParallaxController.cs` |
| **Phase 4: Camera & Gameplay HUD** | Smooth left-offset orthographic follow camera, speed look-ahead, jump zoom, terrain floor protection, responsive safe-area HUD, chrome RPM/Boost gauges, animated pedals | **Implemented & Static-Verified** | `GameplayCameraController.cs`, `CameraLookAhead.cs`, `CameraZoomController.cs`, `TerrainAwareCamera.cs`, `GameplayHUD.cs`, `VehicleDashboardGaugesUI.cs` |
| **Phase 5: Fuel, Coins, Distance, Scoring & Stunts** | Simulation-time fuel drain + `OutOfFuel` coasting recovery, `5/10/15/50/100` pooled coins, guaranteed fuel pacing, monotonic distance tracker, flip & airtime stunt awards | **Implemented & Static-Verified** | `FuelController.cs`, `CollectibleSpawner.cs`, `CollectiblePool.cs`, `CoinCollectible.cs`, `FuelCollectible.cs`, `DistanceTracker.cs`, `StuntController.cs` |
| **Phase 6: Driver Physics, Crash, Game Over, Pause & Restart** | Spring-damped driver animation + head ground overlap sensor, overturn/OOB crash detection, atomic single-commit Game Over results, pause + mobile background auto-pause, full clean restart | **Implemented & Static-Verified** | `DriverController.cs`, `CrashDetector.cs`, `GameOverController.cs`, `PauseMenuController.cs`, `GameOverUI.cs` |
| **Phase 7: Audio, VFX, Save System & Upgrades** | `21` original WAV loops/SFX, dynamic engine pitch + stall fade + tire skid SFX, pooled dust/exhaust/pickup/crash VFX, versioned atomic JSON save with migration & backup, non-mutating runtime upgrade stats | **Implemented & Static-Verified** | `AudioManager.cs`, `EngineAudioController.cs`, `ParticlePool.cs`, `VehicleEffectsController.cs`, `SaveManager.cs`, `UpgradeManager.cs`, `VehicleRuntimeStats.cs` |
| **Phase 8: Optimization, Editor Tools, Tests & Docs** | Object pooling, `HillRacingEditorTools.cs` (`Setup Gameplay`, `Validate Project`, `Create Vehicle`, `Create Stage`), `106` EditMode + `21` PlayMode tests, `Docs/` (15 files) + `Documentation/` sync | **Implemented & Static-Verified** | `HillRacingEditorTools.cs`, `Phase6To15Validators.cs`, `BuildAutomation.cs`, `Assets/_Game/Tests/**`, `Docs/*.md` |

## 3. Script Responsibilities & Dependencies
- Every phase preserves strict inward dependencies toward `HillRacing.Configuration` and `HillRacing.Core`.
- No legacy `UnityEngine.Input` calls; all runtime input uses `com.unity.inputsystem` `1.20.1` + uGUI pointer events.

## 4. Scene Setup, Inspector Configuration & Integration
- Run `Tools → Hill Racing → Setup Gameplay` for idempotent folder/layer verification and scene opening.
- Run `Tools → Hill Racing → Validate Project` after any scene, prefab, or ScriptableObject modification.

## 5. Testing Instructions
- Execute Roslyn compile verification (PASS) and Unity Editor Test Runner (`106` EditMode + `21` PlayMode — pending interactive Editor execution).
- Verify on Android APK via `Tools → Hill Racing → Build → Android Development APK`.

## 6. Known Limitations
- Live Unity Profiler metrics and Play Mode test execution require interactive Unity Editor execution (`QA-001`).
- Release signing keystore must be supplied by the studio before Play Store `.aab` release (`BLK-002`).
