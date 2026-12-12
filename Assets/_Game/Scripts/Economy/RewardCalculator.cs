using System;
using HillRacing.Configuration;

namespace HillRacing.Economy
{
    public readonly struct RunRewardBreakdown
    {
        public readonly long CollectedCoins;
        public readonly long StuntCoins;
        public readonly long DistanceBonusCoins;
        public readonly long NewRecordBonusCoins;
        public readonly long TotalCoins;

        public RunRewardBreakdown(
            long collectedCoins,
            long stuntCoins,
            long distanceBonusCoins,
            long newRecordBonusCoins)
        {
            CollectedCoins = Math.Max(0L, collectedCoins);
            StuntCoins = Math.Max(0L, stuntCoins);
            DistanceBonusCoins = Math.Max(0L, distanceBonusCoins);
            NewRecordBonusCoins = Math.Max(0L, newRecordBonusCoins);

            long sum = CollectedCoins + StuntCoins + DistanceBonusCoins + NewRecordBonusCoins;
            TotalCoins = sum < 0L ? long.MaxValue / 4L : sum;
        }
    }

    public static class RewardCalculator
    {
        public static RunRewardBreakdown CalculateRunRewards(
            EconomyConfig economyConfig,
            long collectedCoins,
            long stuntBonusCoins,
            int maxDistanceMeters,
            bool isNewBestDistance)
        {
            int per100m = economyConfig != null ? Math.Max(0, economyConfig.CoinsPerHundredMetersBonus) : 100;
            int recordBonus = economyConfig != null ? Math.Max(0, economyConfig.NewRecordBonusCoins) : 500;

            long distanceMilestones = Math.Max(0, maxDistanceMeters) / 100L;
            long distanceBonus = distanceMilestones * per100m;
            long newRecordCoins = isNewBestDistance && maxDistanceMeters > 0 ? recordBonus : 0L;

            return new RunRewardBreakdown(
                collectedCoins: Math.Max(0L, collectedCoins),
                stuntCoins: Math.Max(0L, stuntBonusCoins),
                distanceBonusCoins: distanceBonus,
                newRecordBonusCoins: newRecordCoins);
        }

        public static int CalculateAirtimeBonus(EconomyConfig economyConfig, float airtimeSeconds)
        {
            if (airtimeSeconds < 1.0f)
            {
                return 0;
            }

            int baseCoins = economyConfig != null ? Math.Max(0, economyConfig.AirtimeBaseBonusCoins) : 250;
            int perExtraSecond = economyConfig != null ? Math.Max(0, economyConfig.AirtimeBonusPerExtraSecond) : 250;
            int extraWholeSeconds = (int)Math.Floor(airtimeSeconds - 1.0f);
            return baseCoins + (Math.Max(0, extraWholeSeconds) * perExtraSecond);
        }
    }
}
