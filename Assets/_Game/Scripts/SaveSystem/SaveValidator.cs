using System;
using System.Collections.Generic;
using HillRacing.Configuration;
using UnityEngine;

namespace HillRacing.SaveSystem
{
    public static class SaveValidator
    {
        public static PlayerSaveData Sanitize(
            PlayerSaveData raw,
            ContentCatalog catalog = null,
            long maxCoinBalance = 999999999L,
            int maxUpgradeLevel = 10)
        {
            string defaultVehicle = catalog != null && !string.IsNullOrWhiteSpace(catalog.DefaultVehicleId)
                ? catalog.DefaultVehicleId
                : "jeep_default";
            string defaultStage = catalog != null && !string.IsNullOrWhiteSpace(catalog.DefaultStageId)
                ? catalog.DefaultStageId
                : "countryside";

            long clampedMaxCoins = Math.Max(1000L, maxCoinBalance);
            int clampedMaxUpgrade = Math.Max(1, maxUpgradeLevel);

            if (raw == null)
            {
                return PlayerSaveData.CreateDefault(defaultVehicle, defaultStage);
            }

            raw.schemaVersion = Math.Max(1, raw.schemaVersion);
            if (raw.coinBalance < 0L)
            {
                raw.coinBalance = 0L;
            }
            else if (raw.coinBalance > clampedMaxCoins)
            {
                raw.coinBalance = clampedMaxCoins;
            }

            raw.unlockedVehicleIds = DeduplicateNonEmpty(raw.unlockedVehicleIds);
            if (!ContainsIgnoreCase(raw.unlockedVehicleIds, defaultVehicle))
            {
                raw.unlockedVehicleIds.Insert(0, defaultVehicle);
            }

            raw.unlockedStageIds = DeduplicateNonEmpty(raw.unlockedStageIds);
            if (!ContainsIgnoreCase(raw.unlockedStageIds, defaultStage))
            {
                raw.unlockedStageIds.Insert(0, defaultStage);
            }

            if (string.IsNullOrWhiteSpace(raw.selectedVehicleId) ||
                !ContainsIgnoreCase(raw.unlockedVehicleIds, raw.selectedVehicleId) ||
                (catalog != null && catalog.FindVehicleById(raw.selectedVehicleId) == null))
            {
                raw.selectedVehicleId = defaultVehicle;
            }

            if (string.IsNullOrWhiteSpace(raw.selectedStageId) ||
                !ContainsIgnoreCase(raw.unlockedStageIds, raw.selectedStageId) ||
                (catalog != null && catalog.FindStageById(raw.selectedStageId) == null))
            {
                raw.selectedStageId = defaultStage;
            }

            if (raw.vehicleUpgrades == null)
            {
                raw.vehicleUpgrades = new List<VehicleUpgradeSaveEntry>();
            }
            else
            {
                Dictionary<string, VehicleUpgradeSaveEntry> uniqueUpgrades = new Dictionary<string, VehicleUpgradeSaveEntry>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < raw.vehicleUpgrades.Count; i++)
                {
                    VehicleUpgradeSaveEntry entry = raw.vehicleUpgrades[i];
                    if (entry == null || string.IsNullOrWhiteSpace(entry.vehicleId))
                    {
                        continue;
                    }

                    entry.engineLevel = Mathf.Clamp(entry.engineLevel, 0, clampedMaxUpgrade);
                    entry.suspensionLevel = Mathf.Clamp(entry.suspensionLevel, 0, clampedMaxUpgrade);
                    entry.tiresLevel = Mathf.Clamp(entry.tiresLevel, 0, clampedMaxUpgrade);
                    entry.drivetrainLevel = Mathf.Clamp(entry.drivetrainLevel, 0, clampedMaxUpgrade);
                    uniqueUpgrades[entry.vehicleId] = entry;
                }

                raw.vehicleUpgrades = new List<VehicleUpgradeSaveEntry>(uniqueUpgrades.Values);
            }

            if (raw.stageBestDistances == null)
            {
                raw.stageBestDistances = new List<StageRecordSaveEntry>();
            }
            else
            {
                Dictionary<string, StageRecordSaveEntry> uniqueRecords = new Dictionary<string, StageRecordSaveEntry>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < raw.stageBestDistances.Count; i++)
                {
                    StageRecordSaveEntry rec = raw.stageBestDistances[i];
                    if (rec == null || string.IsNullOrWhiteSpace(rec.stageId))
                    {
                        continue;
                    }

                    rec.bestDistanceMeters = Math.Max(0, rec.bestDistanceMeters);
                    if (uniqueRecords.TryGetValue(rec.stageId, out StageRecordSaveEntry existing))
                    {
                        existing.bestDistanceMeters = Math.Max(existing.bestDistanceMeters, rec.bestDistanceMeters);
                    }
                    else
                    {
                        uniqueRecords[rec.stageId] = rec;
                    }
                }

                raw.stageBestDistances = new List<StageRecordSaveEntry>(uniqueRecords.Values);
            }

            if (raw.settings == null)
            {
                raw.settings = new PlayerSettingsSaveData();
            }

            raw.settings.musicVolume = float.IsNaN(raw.settings.musicVolume) ? 0.65f : Mathf.Clamp01(raw.settings.musicVolume);
            raw.settings.sfxVolume = float.IsNaN(raw.settings.sfxVolume) ? 0.85f : Mathf.Clamp01(raw.settings.sfxVolume);
            raw.settings.qualityLevel = Mathf.Clamp(raw.settings.qualityLevel, 0, (int)GraphicsQualityTier.High);
            raw.settings.targetFps = raw.settings.targetFps <= 35 ? 30 : 60;

            if (raw.lifetimeStats == null)
            {
                raw.lifetimeStats = new LifetimeStatisticsSaveData();
            }

            raw.lifetimeStats.totalRuns = Math.Max(0, raw.lifetimeStats.totalRuns);
            raw.lifetimeStats.totalDistanceMeters = Math.Max(0L, raw.lifetimeStats.totalDistanceMeters);
            raw.lifetimeStats.totalCoinsEarned = Math.Max(0L, raw.lifetimeStats.totalCoinsEarned);
            raw.lifetimeStats.totalFlips = Math.Max(0, raw.lifetimeStats.totalFlips);
            raw.lifetimeStats.totalFuelCollected = Math.Max(0, raw.lifetimeStats.totalFuelCollected);

            return raw;
        }

        private static List<string> DeduplicateNonEmpty(List<string> input)
        {
            List<string> result = new List<string>();
            if (input == null)
            {
                return result;
            }

            for (int i = 0; i < input.Count; i++)
            {
                string item = input[i];
                if (!string.IsNullOrWhiteSpace(item) && !ContainsIgnoreCase(result, item))
                {
                    result.Add(item.Trim());
                }
            }

            return result;
        }

        private static bool ContainsIgnoreCase(List<string> list, string target)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i], target, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
