using System;
using System.IO;
using HillRacing.Configuration;
using HillRacing.Core;
using UnityEngine;

namespace HillRacing.SaveSystem
{
    public sealed class SaveManager
    {
        public const string DefaultSaveFileName = "hill_climb_race_save.json";

        private readonly string primaryFilePath;
        private readonly string backupFilePath;
        private readonly string tempFilePath;
        private readonly ContentCatalog catalog;
        private readonly long maxCoinBalance;
        private readonly int maxUpgradeLevel;

        public PlayerSaveData Data { get; private set; }
        public string PrimaryFilePath => primaryFilePath;
        public string BackupFilePath => backupFilePath;
        public bool LastLoadRecoveredFromBackup { get; private set; }
        public bool LastLoadFellBackToDefaults { get; private set; }

        public event Action<PlayerSaveData> SaveChanged;

        public SaveManager(
            ContentCatalog contentCatalog = null,
            string customDirectory = null,
            string fileName = DefaultSaveFileName)
        {
            catalog = contentCatalog;
            maxCoinBalance = contentCatalog != null && contentCatalog.EconomyConfig != null
                ? contentCatalog.EconomyConfig.MaxCoinBalance
                : 999999999L;
            maxUpgradeLevel = contentCatalog != null && contentCatalog.UpgradeConfig != null
                ? contentCatalog.UpgradeConfig.MaxLevel
                : 10;

            string dir = string.IsNullOrWhiteSpace(customDirectory)
                ? Application.persistentDataPath
                : customDirectory;

            primaryFilePath = Path.Combine(dir, fileName);
            backupFilePath = primaryFilePath + ".bak";
            tempFilePath = primaryFilePath + ".tmp";

            LoadOrCreate();
        }

        public PlayerSaveData LoadOrCreate()
        {
            LastLoadRecoveredFromBackup = false;
            LastLoadFellBackToDefaults = false;

            if (TryReadAndParse(primaryFilePath, out PlayerSaveData loaded))
            {
                SaveMigrationService.MigrateToCurrent(loaded, out bool migrated);
                Data = SaveValidator.Sanitize(loaded, catalog, maxCoinBalance, maxUpgradeLevel);
                if (migrated)
                {
                    SaveNow();
                }

                return Data;
            }

            if (TryReadAndParse(backupFilePath, out PlayerSaveData backupLoaded))
            {
                LastLoadRecoveredFromBackup = true;
                SaveMigrationService.MigrateToCurrent(backupLoaded, out _);
                Data = SaveValidator.Sanitize(backupLoaded, catalog, maxCoinBalance, maxUpgradeLevel);
                GameLogger.Warning("Primary save file was invalid or unreadable. Recovered player progress from backup file.");
                SaveNow();
                return Data;
            }

            if (File.Exists(primaryFilePath) || File.Exists(backupFilePath))
            {
                LastLoadFellBackToDefaults = true;
                GameLogger.Warning("Both primary and backup save files were corrupted. Creating fresh default save data.");
            }

            long startCoins = catalog != null && catalog.EconomyConfig != null ? catalog.EconomyConfig.StartingCoins : 0L;
            string defaultVehicle = catalog != null ? catalog.DefaultVehicleId : "jeep_default";
            string defaultStage = catalog != null ? catalog.DefaultStageId : "countryside";

            Data = SaveValidator.Sanitize(
                PlayerSaveData.CreateDefault(defaultVehicle, defaultStage, startCoins),
                catalog,
                maxCoinBalance,
                maxUpgradeLevel);

            SaveNow();
            return Data;
        }

        public bool SaveNow()
        {
            if (Data == null)
            {
                return false;
            }

            try
            {
                Data = SaveValidator.Sanitize(Data, catalog, maxCoinBalance, maxUpgradeLevel);
                string directory = Path.GetDirectoryName(primaryFilePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                string json = JsonUtility.ToJson(Data, true);
                File.WriteAllText(tempFilePath, json);

                if (File.Exists(primaryFilePath))
                {
                    File.Copy(primaryFilePath, backupFilePath, true);
                    File.Delete(primaryFilePath);
                }

                File.Move(tempFilePath, primaryFilePath);
                SaveChanged?.Invoke(Data);
                return true;
            }
            catch (Exception ex)
            {
                GameLogger.Error($"Failed to write save file '{primaryFilePath}': {ex.Message}");
                return false;
            }
        }

        public void ResetProgress()
        {
            long startCoins = catalog != null && catalog.EconomyConfig != null ? catalog.EconomyConfig.StartingCoins : 0L;
            string defaultVehicle = catalog != null ? catalog.DefaultVehicleId : "jeep_default";
            string defaultStage = catalog != null ? catalog.DefaultStageId : "countryside";

            // Preserve user's audio/graphics preferences while resetting gameplay progression.
            PlayerSettingsSaveData preservedSettings = Data != null && Data.settings != null
                ? Data.settings
                : new PlayerSettingsSaveData();

            Data = SaveValidator.Sanitize(
                PlayerSaveData.CreateDefault(defaultVehicle, defaultStage, startCoins),
                catalog,
                maxCoinBalance,
                maxUpgradeLevel);
            Data.settings = preservedSettings;

            SaveNow();
        }

        public bool IsVehicleUnlocked(string vehicleId)
        {
            if (Data == null || string.IsNullOrWhiteSpace(vehicleId))
            {
                return false;
            }

            for (int i = 0; i < Data.unlockedVehicleIds.Count; i++)
            {
                if (string.Equals(Data.unlockedVehicleIds[i], vehicleId, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public bool IsStageUnlocked(string stageId)
        {
            if (Data == null || string.IsNullOrWhiteSpace(stageId))
            {
                return false;
            }

            for (int i = 0; i < Data.unlockedStageIds.Count; i++)
            {
                if (string.Equals(Data.unlockedStageIds[i], stageId, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public void SetSelectedVehicle(string vehicleId, bool saveImmediately = true)
        {
            if (Data == null || !IsVehicleUnlocked(vehicleId))
            {
                return;
            }

            Data.selectedVehicleId = vehicleId;
            if (saveImmediately)
            {
                SaveNow();
            }
        }

        public void SetSelectedStage(string stageId, bool saveImmediately = true)
        {
            if (Data == null || !IsStageUnlocked(stageId))
            {
                return;
            }

            Data.selectedStageId = stageId;
            if (saveImmediately)
            {
                SaveNow();
            }
        }

        public int GetUpgradeLevel(string vehicleId, UpgradeCategory category)
        {
            VehicleUpgradeSaveEntry entry = FindUpgradeEntry(vehicleId, createIfMissing: false);
            return entry != null ? entry.GetLevel(category) : 0;
        }

        public void SetUpgradeLevel(string vehicleId, UpgradeCategory category, int level, bool saveImmediately = true)
        {
            if (Data == null || string.IsNullOrWhiteSpace(vehicleId))
            {
                return;
            }

            VehicleUpgradeSaveEntry entry = FindUpgradeEntry(vehicleId, createIfMissing: true);
            entry.SetLevel(category, Mathf.Clamp(level, 0, maxUpgradeLevel));
            if (saveImmediately)
            {
                SaveNow();
            }
        }

        public int GetStageBestDistance(string stageId)
        {
            if (Data == null || string.IsNullOrWhiteSpace(stageId))
            {
                return 0;
            }

            for (int i = 0; i < Data.stageBestDistances.Count; i++)
            {
                if (string.Equals(Data.stageBestDistances[i].stageId, stageId, StringComparison.OrdinalIgnoreCase))
                {
                    return Data.stageBestDistances[i].bestDistanceMeters;
                }
            }

            return 0;
        }

        public bool RecordStageDistance(string stageId, int distanceMeters, bool saveImmediately = false)
        {
            if (Data == null || string.IsNullOrWhiteSpace(stageId) || distanceMeters <= 0)
            {
                return false;
            }

            for (int i = 0; i < Data.stageBestDistances.Count; i++)
            {
                if (string.Equals(Data.stageBestDistances[i].stageId, stageId, StringComparison.OrdinalIgnoreCase))
                {
                    if (distanceMeters > Data.stageBestDistances[i].bestDistanceMeters)
                    {
                        Data.stageBestDistances[i].bestDistanceMeters = distanceMeters;
                        if (saveImmediately)
                        {
                            SaveNow();
                        }

                        return true;
                    }

                    return false;
                }
            }

            Data.stageBestDistances.Add(new StageRecordSaveEntry
            {
                stageId = stageId,
                bestDistanceMeters = distanceMeters
            });

            if (saveImmediately)
            {
                SaveNow();
            }

            return true;
        }

        private VehicleUpgradeSaveEntry FindUpgradeEntry(string vehicleId, bool createIfMissing)
        {
            if (Data == null || string.IsNullOrWhiteSpace(vehicleId))
            {
                return null;
            }

            for (int i = 0; i < Data.vehicleUpgrades.Count; i++)
            {
                if (string.Equals(Data.vehicleUpgrades[i].vehicleId, vehicleId, StringComparison.OrdinalIgnoreCase))
                {
                    return Data.vehicleUpgrades[i];
                }
            }

            if (!createIfMissing)
            {
                return null;
            }

            VehicleUpgradeSaveEntry created = new VehicleUpgradeSaveEntry { vehicleId = vehicleId };
            Data.vehicleUpgrades.Add(created);
            return created;
        }

        private static bool TryReadAndParse(string path, out PlayerSaveData data)
        {
            data = null;
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                return false;
            }

            try
            {
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json) || !json.TrimStart().StartsWith("{"))
                {
                    return false;
                }

                data = JsonUtility.FromJson<PlayerSaveData>(json);
                return data != null;
            }
            catch
            {
                data = null;
                return false;
            }
        }
    }
}
