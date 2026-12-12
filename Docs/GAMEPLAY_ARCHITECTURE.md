# Gameplay Architecture — Hill Climb Race

**Last Updated:** 2026-12-05

---

## 1. System Purpose
Define the end-to-end runtime architecture for *Hill Climb Race*, connecting startup bootstrap, menus, physics vehicle simulation, deterministic endless terrain, collectibles, fuel, stunts, driver crashes, audio, VFX, upgrades, and atomic local persistence through event-driven, decoupled systems.

## 2. Core Gameplay Flow
```
Bootstrap.unity (SplashScreen -> Animated LoadingScreen -> StartupCoordinator)
  -> MainMenu.unity (Home -> Vehicles / Stages / Garage / Settings -> Scenic Race Loading Overlay)
    -> Gameplay.unity (Initializing -> Loading -> Ready -> Playing)
      -> Driving / Terrain Streaming / Coin & Fuel Collection / Distance & Stunts
      -> Playing <-> OutOfFuel (Engine cut, downhill coasting, optional Fuel Can recovery)
      -> Playing / OutOfFuel <-> Paused (Escape / Pause Button / App Backgrounding)
      -> Crashing (Settle delay) -> GameOver (Atomic reward commit once) -> Results (GameOverUI)
        -> Retry (Restarting -> clean reset) OR Garage / MainMenu
```

## 3. Architecture & Script Responsibilities

| Master Concept | Implemented Production Script(s) | Responsibility |
|---|---|---|
| **Bootstrap & Services** | `AppBootstrapper.cs`, `AppServices.cs`, `AppSessionState.cs`, `StartupCoordinator.cs`, `SceneLoaderService.cs` | Deterministic startup sequence, `SubsystemRegistration` static resets, async scene loading, service locator without competing singletons. |
| **Gameplay Coordinator & FSM** | `GameplayController.cs`, `GameplayStateMachine.cs`, `GameplayRunState.cs`, `RunStatistics.cs`, `GameOverController.cs` | Single-run lifecycle (`Initializing`, `Loading`, `Ready`, `Playing`, `OutOfFuel`, `Paused`, `Crashing`, `GameOver`, `Results`, `Restarting`), duplicate-transition & duplicate-reward prevention, stage gravity management, mobile background auto-pause. |
| **Vehicle Physics** | `VehicleController.cs`, `VehicleSuspension.cs`, `WheelMotorController.cs`, `VehicleDriveLogic.cs`, `VehicleGroundState.cs`, `WheelGroundSensor.cs`, `AirRotationController.cs`, `VehicleVisualController.cs` | `Rigidbody2D` + `WheelJoint2D` physics in `FixedUpdate`, upgrade-aware `VehicleRuntimeStats`, fuel-cutoff coasting, grounded traction assist, airborne pitch & flip control. |
| **Input Routing** | `VehicleInputRouter.cs`, `TouchVehicleInput.cs`, `KeyboardVehicleInput.cs`, `VehicleInputResolver.cs`, `InputSystemUIAutoBinder.cs`, `PedalButton.cs` | Multi-touch hold pedals + New Input System keyboard (`D`/`A`/Arrows/`Escape`/`R`), configurable brake-priority conflict resolution, automatic clear on pause/focus loss/scene unload. |
| **Endless Terrain & Biomes** | `GameplayTerrainBootstrap.cs`, `TerrainGenerator.cs`, `TerrainHeightGenerator.cs`, `TerrainDifficultyController.cs`, `TerrainChunk.cs`, `TerrainChunkPool.cs`, `TerrainMeshBuilder.cs`, `GrassMeshBuilder.cs`, `TerrainColliderBuilder.cs`, `TerrainQueryService.cs` | Deterministic seeded Easy → Medium → Hard hill synthesis, seamless pooled chunks, continuous `EdgeCollider2D`, floating origin support. |
| **Environment & Camera** | `EnvironmentController.cs`, `ParallaxController.cs`, `ParallaxLayer.cs`, `CloudController.cs`, `VegetationController.cs`, `TerrainDecorationSpawner.cs`, `GameplayCameraController.cs`, `CameraLookAhead.cs`, `CameraZoomController.cs`, `TerrainAwareCamera.cs` | Multi-layer parallax backgrounds for 6 biomes, smooth velocity look-ahead, jump zoom-out, zero camera rotation, terrain floor clamping. |
| **Fuel, Coins, Distance, Stunts** | `FuelController.cs`, `CollectibleSpawner.cs`, `CollectiblePool.cs`, `CoinCollectible.cs`, `FuelCollectible.cs`, `DistanceTracker.cs`, `StuntController.cs` | Simulation-time fuel drain & grace timer, 5 coin denominations (`5/10/15/50/100`), guaranteed fuel pacing, monotonic distance tracking, unwrapped 360° flip & airtime awards. |
| **Driver & Crash** | `DriverController.cs`, `CrashDetector.cs` | Second-order spring-damped cartoon driver animation, head-ground `OverlapCircle` impact detection, overturn & out-of-bounds crash checks. |
| **Economy, Upgrades & Save** | `EconomyManager.cs`, `RewardCalculator.cs`, `VehicleUnlockService.cs`, `StageUnlockService.cs`, `UpgradeManager.cs`, `VehicleRuntimeStats.cs`, `SaveManager.cs`, `PlayerSaveData.cs`, `SaveValidator.cs`, `SaveMigrationService.cs` | Pure C# services, immutable base ScriptableObjects, atomic versioned JSON persistence with backup & idempotent run transaction ledger. |
| **HUD, Menus, Audio & VFX** | `GameplayHUD.cs`, `FuelBarUI.cs`, `DistanceDisplayUI.cs`, `CoinCounterUI.cs`, `StuntToastUI.cs`, `VehicleDashboardGaugesUI.cs`, `PauseMenuController.cs`, `GameOverUI.cs`, `MainMenuController.cs`, `AudioManager.cs`, `EngineAudioController.cs`, `ParticlePool.cs`, `VehicleEffectsController.cs` | Event-driven UI, live chrome RPM/Boost dials, pooled SFX/VFX, dynamic engine pitch & tire skid audio. |

## 4. Dependencies
- Unity `6000.6.12f1`, `com.unity.render-pipelines.universal` `17.6.0`, `com.unity.inputsystem` `1.20.1`, `com.unity.ugui` `2.6.0` (with TextMeshPro), Physics2D, Audio.
- Dependency graph points strictly inward toward `HillRacing.Configuration` and `HillRacing.Core`.

## 5. Scene Setup (`Assets/_Game/Scenes/Gameplay.unity`)
- **Systems:** `AppBootstrapper` (when launched directly in Editor) or persistent `AppServices`, `GameplayTerrainBootstrap`, `GameplayController`, `VehicleInputRouter`, `CollectibleSpawner`, `ParticlePool`, `VehicleEffectsController`, `EngineAudioController`.
- **Environment & Terrain:** Active biome `Environment_*` prefab instantiated per `StageConfig` + pooled `TerrainChunk` instances.
- **Player:** Active `Vehicle_*.prefab` spawned via `VehicleSpawner` with `VehicleRuntimeStats` applied.
- **Camera:** Single orthographic `Main Camera` driven by `GameplayCameraController`.
- **UI:** Single `GameplayCanvas` (`SafeArea` → pedals + `GameplayHUDRoot` + `DashboardGauges` + `PauseMenu` + `GameOverPanel`) and single `EventSystem`.

## 6. Inspector Configuration
- Assign `ContentCatalog.asset` on `GameplayController.fallbackCatalog` and `MainMenuController`.
- Assign `UpgradeConfig_Default.asset`, `EconomyConfig_Default.asset`, `AudioConfig_Default.asset`, `QualityConfig_Default.asset`, and `CollectibleSpawn_Default.asset` inside `ContentCatalog.asset`.
- Each `Stage_*.asset` references its own unique `Terrain_*_Default.asset`, `Environment_*_Default.asset`, and `Environment_*.prefab`.

## 7. Integration Instructions
- To add a vehicle: run `Tools → Hill Racing → Create Vehicle`, customize sprites/tuning, and append to `ContentCatalog.asset`.
- To add a stage: run `Tools → Hill Racing → Create Stage`, assign unique Soil/Cap materials & biome prefab, and append to `ContentCatalog.asset`.

## 8. Testing Instructions
- Run `Tools → Hill Racing → Validate Project`.
- Run Unity Test Runner EditMode (`106` tests) and PlayMode (`21` tests).
- Press Play from any scene (`StartupScenePlayModeHook` starts in `Bootstrap.unity` automatically).

## 9. Known Limitations
- Unity Editor Test Runner & Profiler verification remain `NOT VERIFIED` until executed interactively in Unity Editor.
- `Gameplay.unity` uses custom orthographic `GameplayCameraController` rather than Cinemachine (intentional for zero-allocation 2D terrain clamping).
