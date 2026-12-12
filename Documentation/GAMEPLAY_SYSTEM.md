# Core Gameplay System — Hill Climb Race

**Status:** Implemented (Phases 6–8)  
**Primary Scripts:** `GameplayController.cs`, `GameplayStateMachine.cs`, `GameplayRunState.cs`, `RunStatistics.cs`, `DistanceTracker.cs`, `CrashDetector.cs`, `GameOverController.cs`

---

## 1. Gameplay Finite State Machine (`GameplayStateMachine`)

Explicit states enforce clean run flow and guarantee player vehicle controls are enabled **only** in `Playing`:

`Initializing → Ready → Playing ↔ Paused`  
`Playing → Crashing → GameOver → Restarting → Initializing / Ready / Playing`

Illegal transitions (e.g., `Initializing → GameOver` or `GameOver → Playing` without `Restarting`) are explicitly rejected.

---

## 2. Unified Run Initialization & Stage/Vehicle Binding

When `Gameplay.unity` starts (or restarts):
1. `GameplayController.InitializeAndStartRun()` ensures `AppServices` progression services exist (via `AppBootstrapper` or `fallbackCatalog` for direct-scene Play Mode testing).
2. Resolves selected `StageConfig` (`AppServices.StageUnlocks.GetSelectedStage()`), selected `VehicleConfig` (`AppServices.VehicleUnlocks.GetSelectedVehicle()`), and computed `VehicleRuntimeStats` (`AppServices.Upgrades.ComputeRuntimeStats(vehicle)`).
3. Applies stage-specific `Physics2D.gravity` (e.g., `-2.4` on Moon, `-9.81` on Earth biomes) and restores original gravity automatically in `OnDisable()`/`OnDestroy()`.
4. Instructs `GameplayTerrainBootstrap` to swap stage `TerrainConfig`, swap stage `EnvironmentPrefab`, spawn the selected vehicle cleanly with terrain clearance, and apply `VehicleRuntimeStats` without mutating any base ScriptableObject.
5. Initializes `DistanceTracker`, `FuelController`, `StuntController`, `CrashDetector`, `DriverController`, `CollectibleSpawner`, `VehicleEffectsController`, `EngineAudioController`, and `GameplayHUD`.

---

## 3. Distance Tracking (`DistanceTracker`)

- Tracks `CurrentForwardDistanceMeters` and monotonic `MaxForwardDistanceMeters` from `startWorldX` using configurable `WorldUnitsPerMeter`.
- Driving in reverse reduces `CurrentForwardDistanceMeters` but **never** increases `MaxForwardDistanceMeters`.
- Supports floating-origin shifts via `ApplyWorldOriginShift(double deltaX)`.
- Compares live distance against per-stage saved best (`SaveManager.GetStageBestDistance(stageId)`) and fires `NewBestDistanceReached` once per run.

---

## 4. Crash Detection & Game Over (`CrashDetector` & `GameOverController`)

Crash conditions (with `0.75s` spawn grace period and single-trigger dedup latch):
1. **Driver Head Impact (`DriverHeadImpact`):** `DriverController` detects ground overlap at head point with impact speed ≥ `fatalHeadImpactSpeed (2.6)` or inverted orientation pressing head to terrain.
2. **Sustained Overturn (`Overturned`):** Chassis angle `|angle| ≥ 125°` with zero grounded wheels and speed `< 2.2` sustained for `1.65s`.
3. **Fuel Exhaustion (`OutOfFuel`):** Fuel reaches `0` and vehicle stops or exceeds `2.2s` coasting grace.
4. **Out of Bounds (`OutOfBounds`):** Chassis Y falls below `-65`.

On Game Over: controls disable, fuel stops, `RewardCalculator` computes total breakdown (collected coins + stunt bonuses + 100m milestones + new record bonus), `EconomyManager.TryCommitRunReward(runTransactionId, total)` commits **strictly once**, stage best distance & lifetime stats persist via `SaveManager`, and `GameOverUI` presents Retry, Garage, and Main Menu actions.
