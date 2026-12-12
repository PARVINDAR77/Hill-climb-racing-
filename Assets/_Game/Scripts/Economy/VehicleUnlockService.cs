using System;
using HillRacing.Configuration;
using HillRacing.SaveSystem;

namespace HillRacing.Economy
{
    public enum PurchaseResult
    {
        Success = 0,
        AlreadyUnlocked = 1,
        InsufficientFunds = 2,
        InvalidItem = 3
    }

    public sealed class VehicleUnlockService
    {
        private readonly ContentCatalog catalog;
        private readonly SaveManager saveManager;
        private readonly EconomyManager economyManager;

        public event Action<VehicleConfig> VehicleUnlocked;
        public event Action<VehicleConfig> VehicleSelected;

        public VehicleUnlockService(ContentCatalog contentCatalog, SaveManager save, EconomyManager economy)
        {
            catalog = contentCatalog ?? throw new ArgumentNullException(nameof(contentCatalog));
            saveManager = save ?? throw new ArgumentNullException(nameof(save));
            economyManager = economy ?? throw new ArgumentNullException(nameof(economy));
        }

        public bool IsUnlocked(string vehicleId)
        {
            VehicleConfig cfg = catalog.FindVehicleById(vehicleId);
            if (cfg != null && string.Equals(cfg.VehicleId, vehicleId, StringComparison.OrdinalIgnoreCase) && cfg.UnlockCost <= 0)
            {
                return true;
            }

            return saveManager.IsVehicleUnlocked(vehicleId);
        }

        public PurchaseResult TryUnlockVehicle(string vehicleId, bool autoEquip = true)
        {
            VehicleConfig cfg = FindExactVehicle(vehicleId);
            if (cfg == null)
            {
                return PurchaseResult.InvalidItem;
            }

            if (saveManager.IsVehicleUnlocked(cfg.VehicleId))
            {
                return PurchaseResult.AlreadyUnlocked;
            }

            if (cfg.UnlockCost > 0 && !economyManager.TrySpendCoins(cfg.UnlockCost, saveImmediately: false))
            {
                return PurchaseResult.InsufficientFunds;
            }

            saveManager.Data.unlockedVehicleIds.Add(cfg.VehicleId);
            if (autoEquip)
            {
                saveManager.Data.selectedVehicleId = cfg.VehicleId;
            }

            saveManager.SaveNow();
            VehicleUnlocked?.Invoke(cfg);
            if (autoEquip)
            {
                VehicleSelected?.Invoke(cfg);
            }

            return PurchaseResult.Success;
        }

        public bool TrySelectVehicle(string vehicleId)
        {
            VehicleConfig cfg = FindExactVehicle(vehicleId);
            if (cfg == null || !IsUnlocked(cfg.VehicleId))
            {
                return false;
            }

            if (!saveManager.IsVehicleUnlocked(cfg.VehicleId))
            {
                saveManager.Data.unlockedVehicleIds.Add(cfg.VehicleId);
            }

            saveManager.SetSelectedVehicle(cfg.VehicleId, saveImmediately: true);
            VehicleSelected?.Invoke(cfg);
            return true;
        }

        public VehicleConfig GetSelectedVehicle()
        {
            string selectedId = saveManager.Data != null ? saveManager.Data.selectedVehicleId : catalog.DefaultVehicleId;
            return catalog.FindVehicleById(selectedId);
        }

        private VehicleConfig FindExactVehicle(string vehicleId)
        {
            if (catalog.Vehicles == null || string.IsNullOrWhiteSpace(vehicleId))
            {
                return null;
            }

            for (int i = 0; i < catalog.Vehicles.Length; i++)
            {
                if (catalog.Vehicles[i] != null &&
                    string.Equals(catalog.Vehicles[i].VehicleId, vehicleId, StringComparison.OrdinalIgnoreCase))
                {
                    return catalog.Vehicles[i];
                }
            }

            return null;
        }
    }
}
