using System;
using HillRacing.Configuration;
using HillRacing.Economy;
using HillRacing.SaveSystem;

namespace HillRacing.Gameplay
{
    /// <summary>
    /// Finalizes run statistics, calculates reward breakdown, commits rewards strictly ONCE,
    /// updates stage best distance & lifetime stats, and notifies presentation UI.
    /// </summary>
    public sealed class GameOverController
    {
        private readonly EconomyConfig economyConfig;
        private readonly EconomyManager economyManager;
        private readonly SaveManager saveManager;

        public event Action<RunStatistics> RunFinalized;

        public GameOverController(
            EconomyConfig economyCfg = null,
            EconomyManager economy = null,
            SaveManager save = null)
        {
            economyConfig = economyCfg;
            economyManager = economy;
            saveManager = save;
        }

        public RunRewardBreakdown FinalizeRun(RunStatistics stats, CrashReason reason)
        {
            if (stats == null)
            {
                return default;
            }

            if (stats.RewardsCommitted)
            {
                return stats.FinalRewardBreakdown;
            }

            stats.SetCrashReason(reason);

            bool achievedNewBest = stats.MaxDistanceMeters > stats.PreviousStageBestMeters && stats.MaxDistanceMeters > 0;
            if (achievedNewBest)
            {
                stats.UpdateDistance(stats.CurrentDistanceMeters, stats.MaxDistanceMeters, isNewBest: true);
            }

            RunRewardBreakdown breakdown = RewardCalculator.CalculateRunRewards(
                economyConfig,
                stats.CollectedCoins,
                stats.StuntBonusCoins,
                stats.MaxDistanceMeters,
                achievedNewBest);

            stats.MarkRewardsCommitted(breakdown);

            if (saveManager != null && saveManager.Data != null)
            {
                saveManager.RecordStageDistance(stats.StageId, stats.MaxDistanceMeters, saveImmediately: false);
                saveManager.Data.lifetimeStats.totalRuns++;
                saveManager.Data.lifetimeStats.totalDistanceMeters += Math.Max(0, stats.MaxDistanceMeters);
                saveManager.Data.lifetimeStats.totalFlips += stats.TotalFlips;
                saveManager.Data.lifetimeStats.totalFuelCollected += stats.FuelCollectedCount;
            }

            if (economyManager != null)
            {
                economyManager.TryCommitRunReward(stats.RunTransactionId, breakdown.TotalCoins, saveImmediately: true);
            }
            else if (saveManager != null)
            {
                saveManager.SaveNow();
            }

            RunFinalized?.Invoke(stats);
            return breakdown;
        }
    }
}
