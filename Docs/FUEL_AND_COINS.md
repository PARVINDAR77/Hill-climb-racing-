# Fuel, Coins, Distance & Stunts — Hill Climb Race

**Last Updated:** 2026-12-05

---

## 1. System Purpose
Provide the core Hill Climb Racing risk-reward loop: simulation-time fuel tension with downhill coasting recovery, pooled 5-tier collectible coins (`5, 10, 15, 50, 100`), monotonic distance & record tracking, and skill-based mid-air flip and airtime bonus awards.

## 2. Architecture
- **Fuel Lifecycle (`FuelController` + `GameplayController` + `VehicleController`):**
  - Drains in simulation time (`baseDrain + throttleDrain * throttle`) only during active gameplay (`Playing`). Zero drain while paused.
  - Triggers `LowFuelWarningTriggered` at `<= 25%` normalized fuel.
  - When fuel reaches `0`, `GameplayController` transitions `Playing → OutOfFuel`, calls `VehicleController.SetEngineFuelAvailable(false)` (cutting forward engine power while keeping natural rolling momentum, gravity, and braking), and stalls `EngineAudioController`.
  - If the vehicle coasts downhill into a `FuelCollectible` before stopping or exceeding `exhaustionGraceSeconds` (`2.2 s`), `FuelController.Refill(...)` restores fuel, resets the exhaustion timer, re-enables engine power, and transitions cleanly `OutOfFuel → Playing` (`FUEL RECOVERED!`).
  - If the vehicle stops (`speed < 0.35 m/s`) or the grace timer expires, `FuelExhausted` triggers `CrashReason.OutOfFuel` → `Crashing` → `GameOver` → `Results`.
- **Collectible Pooling & Guaranteed Fuel Pacing (`CollectibleSpawner` + `CollectiblePool`):**
  - Pre-pools `CoinCollectible` and `FuelCollectible` instances (trigger colliders on `Layer 10: Collectible`, zero per-chunk Instantiate/Destroy churn).
  - Places coins along terrain-sampled rows (`HillFollowing`) and jump arcs (`JumpArc` past `45 m`), always above terrain height with duplicate-collection prevention (`TryCollect` flag + cleared delegates on `ResetForPool`).
  - Five distinct embossed denominations: `5` (Bronze), `10` (Silver-Sky), `15` (Emerald), `50` (Royal Gold), `100` (Ruby-Gold Mega Coin), escalating with distance and upgrading on hill/jump apexes.
  - `ComputeGuaranteedFuelPositionsInRange` guarantees reachable fuel cans every `~65–105 m` with zero unfair droughts.
- **Distance & Stunts (`DistanceTracker`, `StuntController`, `RunStatistics`):**
  - `DistanceTracker` computes monotonic maximum forward progress in meters from spawn X (immune to reversing back-and-forth and compatible with floating-origin shifts).
  - `StuntController` detects when both wheels leave ground, tracks unwrapped angular rotation via `Mathf.DeltaAngle` (300° flip threshold, 0.65 s airtime threshold), emits live `MidAirFlipCompleted` feedback, confirms safe landing before awarding bonus coins (`+1000` per flip + airtime bonus), and cancels pending rewards on crash.

## 3. Script Responsibilities
- `Assets/_Game/Scripts/Gameplay/FuelController.cs`
- `Assets/_Game/Scripts/Gameplay/DistanceTracker.cs`
- `Assets/_Game/Scripts/Gameplay/StuntController.cs`
- `Assets/_Game/Scripts/Gameplay/RunStatistics.cs`
- `Assets/_Game/Scripts/Collectibles/CollectibleBase.cs`, `CoinCollectible.cs`, `FuelCollectible.cs`, `CollectiblePool.cs`, `CollectibleSpawner.cs`
- `Assets/_Game/Scripts/Configuration/CollectibleSpawnConfig.cs`, `EconomyConfig.cs`

## 4. Dependencies & Inspector Configuration
- Tune coin tiers, arc spacing, and fuel spacing in `Assets/_Game/ScriptableObjects/Gameplay/CollectibleSpawn_Default.asset`.
- Tune flip bonuses, airtime bonuses, and distance/new-record bonuses in `Assets/_Game/ScriptableObjects/Configuration/EconomyConfig_Default.asset`.
- Tune per-vehicle tank capacity and base/throttle drain in `Assets/_Game/ScriptableObjects/Vehicles/Vehicle_*.asset`.

## 5. Scene Setup & Integration
- `CollectibleSpawner` sits in `Gameplay.unity` referencing `CoinCollectible.prefab` and `FuelCollectible.prefab`, initialized per run by `GameplayController` and synced as terrain chunks stream (`SyncWithActiveChunks()`).
- Run coins remain isolated inside `RunStatistics` and are committed to persistent wallet currency **exactly once** per run via `GameOverController.FinalizeRun(...)`.

## 6. Testing Instructions
- EditMode: `GameplayAndCollectiblesTests` (6 tests including `OutOfFuel` coasting recovery & 5 coin tiers), `DriverStuntCrashTests`, `EconomyAndUpgradeTests`.
- PlayMode: `CoreGameplayLoopPlayModeTests` (verifies single-collect trigger guard and engine fuel cutoff toggle).

## 7. Known Limitations
- Interactive Play Mode validation of full jump-arc fuel placement across 6 stages remains `QA-001`.
