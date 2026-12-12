using System;
using HillRacing.Configuration;
using HillRacing.SaveSystem;

namespace HillRacing.Economy
{
    public sealed class StageUnlockService
    {
        private readonly ContentCatalog catalog;
        private readonly SaveManager saveManager;
        private readonly EconomyManager economyManager;

        public event Action<StageConfig> StageUnlocked;
        public event Action<StageConfig> StageSelected;

        public StageUnlockService(ContentCatalog contentCatalog, SaveManager save, EconomyManager economy)
        {
            catalog = contentCatalog ?? throw new ArgumentNullException(nameof(contentCatalog));
            saveManager = save ?? throw new ArgumentNullException(nameof(save));
            economyManager = economy ?? throw new ArgumentNullException(nameof(economy));
        }

        public bool IsUnlocked(string stageId)
        {
            StageConfig cfg = FindExactStage(stageId);
            if (cfg != null && cfg.UnlockCost <= 0)
            {
                return true;
            }

            return saveManager.IsStageUnlocked(stageId);
        }

        public PurchaseResult TryUnlockStage(string stageId, bool autoEquip = true)
        {
            StageConfig cfg = FindExactStage(stageId);
            if (cfg == null)
            {
                return PurchaseResult.InvalidItem;
            }

            if (saveManager.IsStageUnlocked(cfg.StageId))
            {
                return PurchaseResult.AlreadyUnlocked;
            }

            if (cfg.UnlockCost > 0 && !economyManager.TrySpendCoins(cfg.UnlockCost, saveImmediately: false))
            {
                return PurchaseResult.InsufficientFunds;
            }

            saveManager.Data.unlockedStageIds.Add(cfg.StageId);
            if (autoEquip)
            {
                saveManager.Data.selectedStageId = cfg.StageId;
            }

            saveManager.SaveNow();
            StageUnlocked?.Invoke(cfg);
            if (autoEquip)
            {
                StageSelected?.Invoke(cfg);
            }

            return PurchaseResult.Success;
        }

        public bool TrySelectStage(string stageId)
        {
            StageConfig cfg = FindExactStage(stageId);
            if (cfg == null || !IsUnlocked(cfg.StageId))
            {
                return false;
            }

            if (!saveManager.IsStageUnlocked(cfg.StageId))
            {
                saveManager.Data.unlockedStageIds.Add(cfg.StageId);
            }

            saveManager.SetSelectedStage(cfg.StageId, saveImmediately: true);
            StageSelected?.Invoke(cfg);
            return true;
        }

        public StageConfig GetSelectedStage()
        {
            string selectedId = saveManager.Data != null ? saveManager.Data.selectedStageId : catalog.DefaultStageId;
            return catalog.FindStageById(selectedId);
        }

        private StageConfig FindExactStage(string stageId)
        {
            if (catalog.Stages == null || string.IsNullOrWhiteSpace(stageId))
            {
                return null;
            }

            for (int i = 0; i < catalog.Stages.Length; i++)
            {
                if (catalog.Stages[i] != null &&
                    string.Equals(catalog.Stages[i].StageId, stageId, StringComparison.OrdinalIgnoreCase))
                {
                    return catalog.Stages[i];
                }
            }

            return null;
        }
    }
}
