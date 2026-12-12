using System;
using UnityEngine;

namespace HillRacing.Configuration
{
    [CreateAssetMenu(fileName = "ContentCatalog", menuName = "Hill Racing/Configuration/Content Catalog")]
    public sealed class ContentCatalog : ScriptableObject
    {
        [Header("Default Starter IDs")]
        [SerializeField] private string defaultVehicleId = "jeep_default";
        [SerializeField] private string defaultStageId = "countryside";

        [Header("Ordered Content Rosters")]
        [SerializeField] private VehicleConfig[] vehicles;
        [SerializeField] private StageConfig[] stages;

        [Header("Shared Global Configs")]
        [SerializeField] private UpgradeConfig upgradeConfig;
        [SerializeField] private EconomyConfig economyConfig;
        [SerializeField] private AudioConfig audioConfig;
        [SerializeField] private QualityConfig qualityConfig;
        [SerializeField] private CollectibleSpawnConfig defaultCollectibleConfig;
        [SerializeField] private CameraConfig defaultCameraConfig;

        public string DefaultVehicleId => defaultVehicleId;
        public string DefaultStageId => defaultStageId;
        public VehicleConfig[] Vehicles => vehicles;
        public StageConfig[] Stages => stages;
        public UpgradeConfig UpgradeConfig => upgradeConfig;
        public EconomyConfig EconomyConfig => economyConfig;
        public AudioConfig AudioConfig => audioConfig;
        public QualityConfig QualityConfig => qualityConfig;
        public CollectibleSpawnConfig DefaultCollectibleConfig => defaultCollectibleConfig;
        public CameraConfig DefaultCameraConfig => defaultCameraConfig;

        public VehicleConfig FindVehicleById(string vehicleId)
        {
            if (vehicles == null || vehicles.Length == 0)
            {
                return null;
            }

            if (!string.IsNullOrWhiteSpace(vehicleId))
            {
                for (int i = 0; i < vehicles.Length; i++)
                {
                    if (vehicles[i] != null && string.Equals(vehicles[i].VehicleId, vehicleId, StringComparison.OrdinalIgnoreCase))
                    {
                        return vehicles[i];
                    }
                }
            }

            for (int i = 0; i < vehicles.Length; i++)
            {
                if (vehicles[i] != null && string.Equals(vehicles[i].VehicleId, defaultVehicleId, StringComparison.OrdinalIgnoreCase))
                {
                    return vehicles[i];
                }
            }

            return vehicles[0];
        }

        public StageConfig FindStageById(string stageId)
        {
            if (stages == null || stages.Length == 0)
            {
                return null;
            }

            if (!string.IsNullOrWhiteSpace(stageId))
            {
                for (int i = 0; i < stages.Length; i++)
                {
                    if (stages[i] != null && string.Equals(stages[i].StageId, stageId, StringComparison.OrdinalIgnoreCase))
                    {
                        return stages[i];
                    }
                }
            }

            for (int i = 0; i < stages.Length; i++)
            {
                if (stages[i] != null && string.Equals(stages[i].StageId, defaultStageId, StringComparison.OrdinalIgnoreCase))
                {
                    return stages[i];
                }
            }

            return stages[0];
        }

        public bool Validate(out string errorMessage)
        {
            if (vehicles == null || vehicles.Length == 0)
            {
                errorMessage = "ContentCatalog must contain at least one VehicleConfig.";
                return false;
            }

            if (stages == null || stages.Length == 0)
            {
                errorMessage = "ContentCatalog must contain at least one StageConfig.";
                return false;
            }

            for (int i = 0; i < vehicles.Length; i++)
            {
                if (vehicles[i] == null)
                {
                    errorMessage = $"ContentCatalog Vehicles[{i}] is null.";
                    return false;
                }

                if (!vehicles[i].Validate(out string vErr))
                {
                    errorMessage = $"ContentCatalog Vehicles[{i}] invalid: {vErr}";
                    return false;
                }
            }

            for (int i = 0; i < stages.Length; i++)
            {
                if (stages[i] == null)
                {
                    errorMessage = $"ContentCatalog Stages[{i}] is null.";
                    return false;
                }

                if (!stages[i].Validate(out string sErr))
                {
                    errorMessage = $"ContentCatalog Stages[{i}] invalid: {sErr}";
                    return false;
                }
            }

            if (FindVehicleById(defaultVehicleId) == null)
            {
                errorMessage = $"DefaultVehicleId '{defaultVehicleId}' not found in catalog.";
                return false;
            }

            if (FindStageById(defaultStageId) == null)
            {
                errorMessage = $"DefaultStageId '{defaultStageId}' not found in catalog.";
                return false;
            }

            errorMessage = string.Empty;
            return true;
        }

        public static ContentCatalog CreateRuntimeInstance(
            VehicleConfig[] vehicleList,
            StageConfig[] stageList,
            UpgradeConfig upgrades = null,
            EconomyConfig economy = null,
            AudioConfig audio = null,
            QualityConfig quality = null,
            CollectibleSpawnConfig collectibles = null,
            CameraConfig cam = null,
            string starterVehicleId = "jeep_default",
            string starterStageId = "countryside")
        {
            ContentCatalog catalog = CreateInstance<ContentCatalog>();
            catalog.vehicles = vehicleList;
            catalog.stages = stageList;
            catalog.upgradeConfig = upgrades ?? UpgradeConfig.CreateRuntimeInstance();
            catalog.economyConfig = economy ?? EconomyConfig.CreateRuntimeInstance();
            catalog.audioConfig = audio ?? AudioConfig.CreateRuntimeInstance();
            catalog.qualityConfig = quality ?? QualityConfig.CreateRuntimeInstance();
            catalog.defaultCollectibleConfig = collectibles ?? CollectibleSpawnConfig.CreateRuntimeInstance();
            catalog.defaultCameraConfig = cam;
            catalog.defaultVehicleId = starterVehicleId;
            catalog.defaultStageId = starterStageId;
            return catalog;
        }
    }
}
