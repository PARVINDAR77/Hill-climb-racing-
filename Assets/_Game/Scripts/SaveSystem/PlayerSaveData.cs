using System;
using System.Collections.Generic;
using HillRacing.Configuration;

namespace HillRacing.SaveSystem
{
    [Serializable]
    public sealed class VehicleUpgradeSaveEntry
    {
        public string vehicleId;
        public int engineLevel;
        public int suspensionLevel;
        public int tiresLevel;
        public int drivetrainLevel;

        public int GetLevel(UpgradeCategory category)
        {
            return category switch
            {
                UpgradeCategory.Engine => engineLevel,
                UpgradeCategory.Suspension => suspensionLevel,
                UpgradeCategory.Tires => tiresLevel,
                UpgradeCategory.Drivetrain => drivetrainLevel,
                _ => 0
            };
        }

        public void SetLevel(UpgradeCategory category, int level)
        {
            switch (category)
            {
                case UpgradeCategory.Engine:
                    engineLevel = level;
                    break;
                case UpgradeCategory.Suspension:
                    suspensionLevel = level;
                    break;
                case UpgradeCategory.Tires:
                    tiresLevel = level;
                    break;
                case UpgradeCategory.Drivetrain:
                    drivetrainLevel = level;
                    break;
            }
        }
    }

    [Serializable]
    public sealed class StageRecordSaveEntry
    {
        public string stageId;
        public int bestDistanceMeters;
    }

    [Serializable]
    public sealed class PlayerSettingsSaveData
    {
        public float musicVolume = 0.65f;
        public float sfxVolume = 0.85f;
        public bool vibrationEnabled = true;
        public int qualityLevel = (int)GraphicsQualityTier.High;
        public int targetFps = 60;
    }

    [Serializable]
    public sealed class LifetimeStatisticsSaveData
    {
        public int totalRuns;
        public long totalDistanceMeters;
        public long totalCoinsEarned;
        public int totalFlips;
        public int totalFuelCollected;
    }

    [Serializable]
    public sealed class PlayerSaveData
    {
        public const int CurrentSchemaVersion = 1;

        public int schemaVersion = CurrentSchemaVersion;
        public long coinBalance;
        public string selectedVehicleId = "jeep_default";
        public string selectedStageId = "countryside";
        public List<string> unlockedVehicleIds = new List<string>();
        public List<string> unlockedStageIds = new List<string>();
        public List<VehicleUpgradeSaveEntry> vehicleUpgrades = new List<VehicleUpgradeSaveEntry>();
        public List<StageRecordSaveEntry> stageBestDistances = new List<StageRecordSaveEntry>();
        public PlayerSettingsSaveData settings = new PlayerSettingsSaveData();
        public LifetimeStatisticsSaveData lifetimeStats = new LifetimeStatisticsSaveData();

        public static PlayerSaveData CreateDefault(
            string defaultVehicleId = "jeep_default",
            string defaultStageId = "countryside",
            long startingCoins = 0)
        {
            string vehicleId = string.IsNullOrWhiteSpace(defaultVehicleId) ? "jeep_default" : defaultVehicleId;
            string stageId = string.IsNullOrWhiteSpace(defaultStageId) ? "countryside" : defaultStageId;

            PlayerSaveData data = new PlayerSaveData
            {
                schemaVersion = CurrentSchemaVersion,
                coinBalance = Math.Max(0L, startingCoins),
                selectedVehicleId = vehicleId,
                selectedStageId = stageId,
                unlockedVehicleIds = new List<string> { vehicleId },
                unlockedStageIds = new List<string> { stageId },
                vehicleUpgrades = new List<VehicleUpgradeSaveEntry>(),
                stageBestDistances = new List<StageRecordSaveEntry>(),
                settings = new PlayerSettingsSaveData(),
                lifetimeStats = new LifetimeStatisticsSaveData()
            };

            return data;
        }
    }
}
