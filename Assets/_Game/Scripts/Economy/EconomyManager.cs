using System;
using System.Collections.Generic;
using HillRacing.Configuration;
using HillRacing.SaveSystem;

namespace HillRacing.Economy
{
    public sealed class EconomyManager
    {
        private readonly SaveManager saveManager;
        private readonly long maxBalance;
        private readonly HashSet<string> committedTransactionIds = new HashSet<string>(StringComparer.Ordinal);

        public long CoinBalance => saveManager != null && saveManager.Data != null ? saveManager.Data.coinBalance : 0L;
        public long MaxBalance => maxBalance;

        public event Action<long, long> CoinBalanceChanged;

        public EconomyManager(SaveManager save, EconomyConfig config = null)
        {
            saveManager = save ?? throw new ArgumentNullException(nameof(save));
            maxBalance = config != null ? Math.Max(1000L, config.MaxCoinBalance) : 999999999L;
        }

        public bool CanAfford(long amount)
        {
            return amount >= 0L && CoinBalance >= amount;
        }

        public bool TryAddCoins(long amount, bool saveImmediately = true)
        {
            if (amount <= 0L || saveManager.Data == null)
            {
                return false;
            }

            long before = saveManager.Data.coinBalance;
            long after = before > maxBalance - amount ? maxBalance : before + amount;
            saveManager.Data.coinBalance = after;
            saveManager.Data.lifetimeStats.totalCoinsEarned =
                saveManager.Data.lifetimeStats.totalCoinsEarned > long.MaxValue - amount
                    ? long.MaxValue
                    : saveManager.Data.lifetimeStats.totalCoinsEarned + amount;

            if (saveImmediately)
            {
                saveManager.SaveNow();
            }

            CoinBalanceChanged?.Invoke(before, after);
            return true;
        }

        /// <summary>
        /// Credits a run reward idempotently using a unique runTransactionId so duplicate UI taps
        /// or repeat game-over callbacks can never commit the same run reward twice.
        /// </summary>
        public bool TryCommitRunReward(string runTransactionId, long totalRewardCoins, bool saveImmediately = true)
        {
            if (string.IsNullOrWhiteSpace(runTransactionId) || committedTransactionIds.Contains(runTransactionId))
            {
                return false;
            }

            committedTransactionIds.Add(runTransactionId);
            if (totalRewardCoins <= 0L)
            {
                if (saveImmediately)
                {
                    saveManager.SaveNow();
                }

                return true;
            }

            return TryAddCoins(totalRewardCoins, saveImmediately);
        }

        public bool TrySpendCoins(long cost, bool saveImmediately = true)
        {
            if (cost < 0L || saveManager.Data == null)
            {
                return false;
            }

            if (cost == 0L)
            {
                return true;
            }

            long before = saveManager.Data.coinBalance;
            if (before < cost)
            {
                return false;
            }

            long after = before - cost;
            saveManager.Data.coinBalance = after;

            if (saveImmediately)
            {
                saveManager.SaveNow();
            }

            CoinBalanceChanged?.Invoke(before, after);
            return true;
        }
    }
}
