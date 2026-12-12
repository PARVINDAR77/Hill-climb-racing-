using System;
using HillRacing.Configuration;
using HillRacing.Economy;
using HillRacing.SaveSystem;

namespace HillRacing.Upgrades
{
    public enum UpgradePurchaseResult
    {
        Success = 0,
        AlreadyMaxLevel = 1,
        InsufficientFunds = 2,
        VehicleLocked = 3,
        InvalidVehicle = 4
    }

    public sealed class UpgradeManager
    {
        private readonly ContentCatalog catalog;
        private readonly UpgradeConfig upgradeConfig;
        private readonly SaveManager saveManager;
        private readonly EconomyManager economyManager;

        public UpgradeConfig Config => upgradeConfig;
        public int MaxLevel => upgradeConfig != null ? upgradeConfig.MaxLevel : 10;

        public event Action<string, UpgradeCategory, int> VehicleUpgraded;

        public UpgradeManager(
            ContentCatalog contentCatalog,
            UpgradeConfig config,
            SaveManager save,
            EconomyManager economy)
        {
            catalog = contentCatalog ?? throw new ArgumentNullException(nameof(contentCatalog));
            upgradeConfig = config ?? throw new ArgumentNullException(nameof(config));
            saveManager = save ?? throw new ArgumentNullException(nameof(save));
            economyManager = economy ?? throw new ArgumentNullException(nameof(economy));
        }

        public int GetCurrentLevel(string vehicleId, UpgradeCategory category)
        {
            return saveManager.GetUpgradeLevel(vehicleId, category);
        }

        public bool IsMaxLevel(string vehicleId, UpgradeCategory category)
        {
            return GetCurrentLevel(vehicleId, category) >= MaxLevel;
        }

        public int GetNextUpgradeCost(string vehicleId, UpgradeCategory category)
        {
            int current = GetCurrentLevel(vehicleId, category);
            return upgradeConfig.GetUpgradeCost(category, current);
        }

        public UpgradePurchaseResult TryPurchaseUpgrade(string vehicleId, UpgradeCategory category)
        {
            VehicleConfig vehicle = catalog.FindVehicleById(vehicleId);
            if (vehicle == null || !string.Equals(vehicle.VehicleId, vehicleId, StringComparison.OrdinalIgnoreCase))
            {
                return UpgradePurchaseResult.InvalidVehicle;
            }

            if (vehicle.UnlockCost > 0 && !saveManager.IsVehicleUnlocked(vehicle.VehicleId))
            {
                return UpgradePurchaseResult.VehicleLocked;
            }

            int currentLevel = GetCurrentLevel(vehicle.VehicleId, category);
            if (currentLevel >= MaxLevel)
            {
                return UpgradePurchaseResult.AlreadyMaxLevel;
            }

            int cost = upgradeConfig.GetUpgradeCost(category, currentLevel);
            if (!economyManager.TrySpendCoins(cost, saveImmediately: false))
            {
                return UpgradePurchaseResult.InsufficientFunds;
            }

            int nextLevel = currentLevel + 1;
            saveManager.SetUpgradeLevel(vehicle.VehicleId, category, nextLevel, saveImmediately: true);
            VehicleUpgraded?.Invoke(vehicle.VehicleId, category, nextLevel);
            return UpgradePurchaseResult.Success;
        }

        public VehicleRuntimeStats ComputeRuntimeStats(VehicleConfig vehicleConfig)
        {
            if (vehicleConfig == null)
            {
                return VehicleRuntimeStats.FromBaseConfig(null);
            }

            string id = vehicleConfig.VehicleId;
            return VehicleRuntimeStats.Build(
                config: vehicleConfig,
                upgradeConfig: upgradeConfig,
                engineLevel: GetCurrentLevel(id, UpgradeCategory.Engine),
                suspensionLevel: GetCurrentLevel(id, UpgradeCategory.Suspension),
                tiresLevel: GetCurrentLevel(id, UpgradeCategory.Tires),
                drivetrainLevel: GetCurrentLevel(id, UpgradeCategory.Drivetrain));
        }
    }
}
