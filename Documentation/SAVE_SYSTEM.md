# Persistent Local Save System — Hill Climb Race

**Status:** Implemented (Phase 12)  
**Primary Scripts:** `PlayerSaveData.cs`, `SaveValidator.cs`, `SaveMigrationService.cs`, `SaveManager.cs`

---

## 1. Storage Format & Schema (`v1`)

- Persists structured JSON to `Application.persistentDataPath/hill_climb_race_save.json` using stable string content identifiers (never array indices):
  - `schemaVersion` (`1`)
  - `coinBalance` (`long`)
  - `selectedVehicleId`, `selectedStageId`
  - `unlockedVehicleIds`, `unlockedStageIds`
  - `vehicleUpgrades` (`vehicleId`, `engineLevel`, `suspensionLevel`, `tiresLevel`, `drivetrainLevel`)
  - `stageBestDistances` (`stageId`, `bestDistanceMeters`)
  - `settings` (`musicVolume`, `sfxVolume`, `vibrationEnabled`, `qualityLevel`, `targetFps`)
  - `lifetimeStats` (`totalRuns`, `totalDistanceMeters`, `totalCoinsEarned`, `totalFlips`, `totalFuelCollected`)
- Contains zero secrets and does not claim client-side tamper-proofness (offline single-player design).

---

## 2. Atomic Writes, Backup Recovery & Migration

1. **Atomic Write-and-Swap:** `SaveManager.SaveNow()` serializes sanitized data to `.tmp`, copies the last good primary file to `.bak`, replaces primary with `.tmp`, and notifies subscribers.
2. **Corruption Recovery:** If primary JSON is unreadable/corrupted on load, `SaveManager` automatically restores from `.bak` (`LastLoadRecoveredFromBackup = true`). If both are corrupted, fresh sanitized defaults are created (`LastLoadFellBackToDefaults = true`).
3. **Validation (`SaveValidator`):** Clamps coins, upgrade levels, volumes, quality/FPS settings, deduplicates unlocks, and guarantees default starter vehicle (`jeep_default`) and stage (`countryside`) remain unlocked.
4. **Schema Migration (`SaveMigrationService`):** Migrates legacy `v0` data into `v1` automatically and provides an ordered forward migration hook.
5. **Save Triggers:** Fires on run finalization, vehicle/stage unlocks, upgrade purchases, settings edits, `OnApplicationPause(true)`, and `OnApplicationQuit()` — never per frame. `ResetProgress()` requires explicit user confirmation in `SettingsUI` and preserves user audio/graphics preferences.
