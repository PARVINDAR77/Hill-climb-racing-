# Software Architecture — Hill Climb Race

## 1. Architectural Principles

- **Modular & Data-Driven:** Configuration lives in `ScriptableObject` assets (`Assets/_Game/ScriptableObjects/`), separated from runtime code.
- **Explicit Composition Root:** `AppBootstrapper` in `Bootstrap.unity` owns application startup order and registers core services into `AppServices`. There are no hidden lazy-instantiated MonoBehaviour singletons scattered across scenes.
- **Interface-Driven Services:** Core services (`IGameStateService`, `ISceneLoader`, and planned future services) expose clean interfaces so business logic can be unit-tested in EditMode without loading scenes.
- **Zero Circular Dependencies:** All game runtime code resides in `HillRacing.Runtime` (`Assets/_Game/Scripts/`), with clear directional layering (Configuration → Core Abstractions → Feature Systems → UI/Presentation).
- **Domain-Reload-Safe Statics:** Because `EditorSettings.asset` disables Domain Reload on Play (`m_EnterPlayModeOptions: 3`), all static state resets via `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`.

---

## 2. Assembly Structure (Updated in Phase 3)

| Assembly | Path | Platforms | References |
|---|---|---|---|
| `HillRacing.Runtime` | `Assets/_Game/Scripts/HillRacing.Runtime.asmdef` | All | `UnityEngine.UI`, `Unity.TextMeshPro`, `Unity.InputSystem` |
| `HillRacing.Editor` | `Assets/_Game/Editor/HillRacing.Editor.asmdef` | Editor only | `HillRacing.Runtime`, `UnityEngine.UI`, `Unity.TextMeshPro`, `Unity.InputSystem` |
| `HillRacing.Tests.EditMode` | `Assets/_Game/Tests/EditMode/HillRacing.Tests.EditMode.asmdef` | Editor only | `HillRacing.Runtime`, `HillRacing.Editor`, `UnityEngine.UI`, `Unity.TextMeshPro`, `Unity.InputSystem`, `UnityEngine.TestRunner`, `UnityEditor.TestRunner`, `nunit.framework.dll` |
| `HillRacing.Tests.PlayMode` | `Assets/_Game/Tests/PlayMode/HillRacing.Tests.PlayMode.asmdef` | All (Tests) | `HillRacing.Runtime`, `UnityEngine.UI`, `Unity.TextMeshPro`, `Unity.InputSystem`, `UnityEngine.TestRunner`, `UnityEditor.TestRunner`, `nunit.framework.dll` |

Pre-existing template scripts remain untouched in Unity's default `Assembly-CSharp` / `Assembly-CSharp-Editor`, fully decoupled from `HillRacing.*`.

---

## 3. Dependency Direction

```text
+-------------------------------------------------------------------+
|  UI & Presentation [Implemented Phases 2-9]                       |
|  UI.Loading | UI.Controls | UI.Animation | UI.Gameplay | UI.Menu  |
+-------------------------------------------------------------------+
                                  |
                                  v
+-------------------------------------------------------------------+
|  Gameplay, Vehicles, World, Audio & Effects [Implemented P3-13]   |
|  Input | Vehicles | Physics | Terrain | Camera | Environment      |
|  Collectibles | Gameplay | Audio | Effects                        |
+-------------------------------------------------------------------+
                                  |
                                  v
+-------------------------------------------------------------------+
|  Core, Economy, Upgrades & Save Services [Implemented P1-12]      |
|  AppBootstrapper | AppServices | GameStateManager | SceneLoader   |
|  SaveManager | EconomyManager | UpgradeManager | UnlockServices   |
|  QualitySettingsController | AppSessionState | GameLogger         |
+-------------------------------------------------------------------+
                                  |
                                  v
+-------------------------------------------------------------------+
|  Data Configuration (HillRacing.Configuration) [Implemented P1-13]|
|  GameConfig | ContentCatalog | VehicleConfig | StageConfig        |
|  TerrainConfig | CameraConfig | EnvironmentConfig | UpgradeConfig |
|  EconomyConfig | AudioConfig | QualityConfig | CollectibleConfig  |
+-------------------------------------------------------------------+
```

---

## 4. System Responsibilities & Implementation Status

| Domain / Namespace | Responsibility | Status |
|---|---|---|
| `HillRacing.Configuration` | ScriptableObject data definitions (`GameConfig`, `LoadingScreenConfig`, `VehicleConfig`, `TerrainConfig`, `CameraConfig`, `EnvironmentConfig`, future `StageConfig`, `UpgradeConfig`) | **Implemented (Phases 1–5):** `GameConfig`, `LoadingScreenConfig`, `VehicleConfig` + `Vehicle_Jeep_Default`, `TerrainConfig` + `Terrain_Countryside_Default`, `CameraConfig` + `Camera_Countryside_Default`, `EnvironmentConfig` + `Environment_Countryside_Default` |
| `HillRacing.Core` (Bootstrap) | Single persistent application entry point, validation, runtime FPS/VSync/sleep setup, startup handoff | **Implemented (Phases 1–2):** `AppBootstrapper.cs` |
| `HillRacing.Core.Startup` | Deterministic startup orchestration, real async scene loading with activation control, weighted monotonic progress math | **Implemented (Phase 2):** `StartupCoordinator.cs`, `SceneLoadingService.cs`, `IAsyncSceneOperation.cs`, `StartupProgressCalculator.cs` |
| `HillRacing.Core` (Service Registry) | Explicit composition root access (`Config`, `GameState`, `SceneLoader`) with deterministic `Reset()` | **Implemented (Phase 1):** `AppServices.cs` |
| `HillRacing.Core` (Game State) | Explicit high-level lifecycle state tracking (`Uninitialized`, `Bootstrapping`, `Splash`, `Loading`, `MainMenu`, `Gameplay`, `Paused`, `GameOver`) | **Implemented (Phases 1–2):** `GameState.cs`, `IGameStateService.cs`, `GameStateManager.cs` |
| `HillRacing.Core` (Scene Management) | Validated synchronous and asynchronous scene loading wrapper | **Implemented (Phase 1):** `ISceneLoader.cs`, `SceneLoaderService.cs` |
| `HillRacing.Core` (Logging) | Config-gated development logging with consistent `[HillRacing]` prefix | **Implemented (Phase 1):** `GameLogger.cs` |
| `HillRacing.Input` | Platform-agnostic driving input (`VehicleInputState`, `IVehicleInputSource`, `VehicleInputResolver`, `KeyboardVehicleInput`, `TouchVehicleInput`, `VehicleInputRouter`) | **Implemented (Phase 3)** |
| `HillRacing.Physics` | 2D vehicle drive logic, `WheelJoint2D` suspension, motor control, zero-alloc wheel ground sensors, airborne pitch control (`VehicleDriveLogic`, `VehicleSuspension`, `WheelMotorController`, `WheelGroundSensor`, `VehicleGroundState`, `AirRotationController`) | **Implemented (Phase 3);** Driver joints & crash detection **Planned (Phase 7)** |
| `HillRacing.Vehicles` | Vehicle coordinator, dynamic strut visuals, spawning, reset/respawn, and temporary dev test track (`VehicleController`, `VehicleVisualController`, `VehicleSpawner`, `VehicleResetController`, `DevelopmentTestTrack`) | **Implemented (Phase 3)** |
| `HillRacing.UI.Loading` | Studio splash screen, 14-layer animated loading screen, separated vehicle animation, progress presenter, safe area, screen fades, rotating tips, error panel | **Implemented (Phase 2)** |
| `HillRacing.UI.Controls` | Multi-touch press-and-hold `PedalButton` with cancellation safety, `VehicleDebugOverlay`, `TerrainDebugOverlay`, and `CameraEnvironmentDebugOverlay` | **Implemented (Phases 3–5)** |
| `HillRacing.Camera` | Production lightweight 2D orthographic gameplay camera (`GameplayCameraController`, `CameraTargetProvider`, `CameraLookAhead`, `CameraZoomController`, `TerrainAwareCamera`) + legacy Phase 3 `DevelopmentFollowCamera` (retained for `VehiclePhysicsTest.unity`) | **Implemented (Phase 5)** — Custom Lightweight Orthographic Camera (Option A; zero Cinemachine dependency) |
| `HillRacing.Editor` | Automated Editor phase validation & build tools | **Implemented (Phases 1–15):** `Phase1FoundationValidator`..`Phase6To15Validators`, `BuildAutomation` |
| `HillRacing.Collectibles` | Pooled coins (`5/25/100/500`), reachable fuel cans, deterministic chunk spawning | **Implemented (Phase 6)** |
| `HillRacing.Gameplay` | Explicit run FSM, distance tracking, fuel consumption, unwrapped stunts, crash detection, Game Over rewards | **Implemented (Phases 6–7)** |
| `HillRacing.Economy` & `HillRacing.Upgrades` | Overflow-safe coin wallet, vehicle/stage unlock services, 4×10 non-mutating runtime upgrades | **Implemented (Phases 10 & 12)** |
| `HillRacing.SaveSystem` | Versioned JSON persistence (`Schema v1`) with atomic `.tmp`/`.bak` backup recovery & migration | **Implemented (Phase 12)** |
| `HillRacing.UI` (`Gameplay`, `Menu`, `Animation`) | Complete HUD, Pause, Game Over, Main Menu, Vehicle/Stage Selection, Garage Upgrades, Settings & UI animations | **Implemented (Phases 8–9)** |
| `HillRacing.Audio` & `HillRacing.Effects` | Pooled SFX voices, music pause ducking, dynamic engine pitch, pooled sprite particles & quality scaling | **Implemented (Phases 13–14)** |

---

## 5. Initialization Flow (Updated in Phase 2)

See [LOADING_ARCHITECTURE.md](LOADING_ARCHITECTURE.md) for the complete Phase 2 startup lifecycle (`AppBootstrapper` → `StartupCoordinator` → `SplashScreenController` → `ScreenTransitionController` → `LoadingScreenController` → real `SceneLoadingService.BeginLoadAsync("MainMenu")` → `100%` completion → Fade Out → Activate `MainMenu`).

---

## 6. Future Integration Points

- **Phase 6 (Collectibles, Fuel & Distance):** Query `TerrainGenerator.QueryService` (`TryGetSurfaceSampleAtX`, `GetSurfacePosition`, `IsSlopeSuitableForPlacement`) to spawn pooled coin arcs and fuel cans along active terrain contours while keeping `Collectibles` sorting layer (`100009`) cleanly readable above `TerrainDecorations` (`Z = 0.05`) and behind/aligned with `Vehicle` (`Z = 0.0`).
- **Phase 7 (Driver Ragdoll & Crash):** Extend `DriverVisualRoot` on `Vehicle_Jeep.prefab` with `Driver` layer (`9`) rigidbodies, joints, and head-impact crash detection.
- **Phase 11 (Upgrades):** Feed upgrade multipliers into `VehicleSuspension.ApplyUpgradeMultipliers(...)` and `VehicleConfig` engine/tire modifiers.
- **Phase 12 (Save System):** Initialize `ISaveService` and load player progression during `AppBootstrapper` before transitioning to `MainMenu`.
- **Phase 13 (Additional Biomes & Vehicles):** Create additional `EnvironmentConfig` + `CameraConfig` ScriptableObject profiles and biome art sets reusing `EnvironmentController`, `ParallaxController`, and `TerrainDecorationSpawner`.
- **Phase 14 (Audio):** Initialize `IAudioService` during bootstrap and drive dynamic engine pitch from `WheelMotorController` / `VehicleController` telemetry.
