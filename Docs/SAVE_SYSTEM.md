# Save & Progression Architecture — Hill Climb Race

**Last Updated:** 2026-12-05

---

## 1. System Purpose
Persist player currency, per-stage best distances, unlocked vehicles and stages, per-vehicle upgrade levels, audio/quality preferences, and committed run transaction IDs safely across sessions using versioned atomic local JSON storage.

## 2. Architecture
- **Strict Runtime vs Save Separation:** Live run coins, distance, fuel, and stunts live solely in `RunStatistics`. Persistent data (`PlayerSaveData`) is mutated only through validated service calls (`EconomyManager`, `UpgradeManager`, `VehicleUnlockService`, `StageUnlockService`, `GameOverController`).
- **Atomic Write + Backup Recovery (`SaveManager`):** Writes JSON to a temporary `.tmp` file first, replaces the primary save file atomically, and maintains a `.bak` backup file. On load, if the primary file is missing or corrupted, `SaveManager` automatically falls back to `.bak` or creates a clean default `PlayerSaveData` via `SaveValidator`.
- **Duplicate Reward Prevention:** `RunStatistics` generates a unique `RunTransactionId` per run; `PlayerSaveData.committedRunIds` records committed IDs so `GameOverController.FinalizeRun(...)` can never double-credit a completed run.
- **Versioned Migration (`SaveMigrationService`):** Inspects `saveVersion` and runs ordered forward migrations before validation.

## 3. Script Responsibilities
- `Assets/_Game/Scripts/SaveSystem/PlayerSaveData.cs` — Serializable DTO containing `saveVersion`, `totalCoins`, `selectedVehicleId`, `selectedStageId`, `unlockedVehicleIds`, `unlockedStageIds`, `vehicleUpgrades` (`Engine`, `Suspension`, `Tires`, `Fuel`, `Drivetrain`), `stageRecords` (best meters per stage), `settings` (music/SFX volume, quality tier, FPS target), and `committedRunIds`.
- `Assets/_Game/Scripts/SaveSystem/SaveManager.cs` — Load, atomic save, backup fallback, reset, and typed helper queries (`GetStageBestDistance`, `UpdateStageBestDistance`, `HasCommittedRun`, `MarkRunCommitted`).
- `Assets/_Game/Scripts/SaveSystem/SaveValidator.cs` — Clamps invalid negative coins/volumes/levels, removes duplicates, guarantees starter vehicle (`jeep_default`) and starter stage (`countryside`) remain unlocked.
- `Assets/_Game/Scripts/SaveSystem/SaveMigrationService.cs` — Schema version upgrade pipeline.
- `Assets/_Game/Scripts/Economy/EconomyManager.cs`, `RewardCalculator.cs`, `VehicleUnlockService.cs`, `StageUnlockService.cs` — Wallet credits/spends, run payout breakdown, vehicle/stage unlock & selection rules.
- `Assets/_Game/Scripts/Upgrades/UpgradeManager.cs` & `VehicleRuntimeStats.cs` — Calculates upgrade costs and final non-mutating runtime vehicle stats from `VehicleConfig + UpgradeConfig + saved levels`.

## 4. Dependencies
- `UnityEngine.JsonUtility`, `System.IO`, `ContentCatalog`, `EconomyConfig`, `UpgradeConfig`.

## 5. Scene Setup & Inspector Configuration
- Bootstrapped automatically by `AppServices.EnsureProgressionServices(ContentCatalog)` in `Bootstrap.unity`, `MainMenu.unity`, and `Gameplay.unity`.
- Save path defaults to `Path.Combine(Application.persistentDataPath, "hill_climb_save.json")` (overridable in unit tests via custom path).

## 6. Integration Instructions
- Always commit run rewards via `GameOverController.FinalizeRun(runStats, crashReason)`.
- Never mutate `VehicleConfig` or `StageConfig` fields at runtime; always compute runtime values through `UpgradeManager.ComputeRuntimeStats(vehicleConfig)`.

## 7. Testing Instructions
- EditMode: `SaveSystemTests` (atomic persistence, corruption fallback to `.bak`, migration, duplicate transaction rejection), `EconomyAndUpgradeTests` (currency math, unlock/selection, non-mutating upgrades).
- PlayMode: `MenuAndPersistencePlayModeTests`.

## 8. Known Limitations
- Offline-only local persistence (`Application.persistentDataPath`); cloud sync (Google Play Games / iCloud) is out of scope for v1.0.
