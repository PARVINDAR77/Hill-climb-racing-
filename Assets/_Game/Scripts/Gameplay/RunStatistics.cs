using System;
using HillRacing.Economy;

namespace HillRacing.Gameplay
{
    /// <summary>
    /// Mutable per-run telemetry kept strictly separate from permanent PlayerSaveData.
    /// </summary>
    public sealed class RunStatistics
    {
        public string RunTransactionId { get; private set; }
        public string StageId { get; private set; }
        public string VehicleId { get; private set; }

        public long CollectedCoins { get; private set; }
        public long StuntBonusCoins { get; private set; }
        public int CurrentDistanceMeters { get; private set; }
        public int MaxDistanceMeters { get; private set; }
        public int PreviousStageBestMeters { get; private set; }
        public bool IsNewBestDistance { get; private set; }

        public int FuelCollectedCount { get; private set; }
        public float TotalAirtimeSeconds { get; private set; }
        public int FrontFlipCount { get; private set; }
        public int BackFlipCount { get; private set; }
        public float RunDurationSeconds { get; private set; }
        public CrashReason CrashReason { get; private set; }
        public bool RewardsCommitted { get; private set; }
        public RunRewardBreakdown FinalRewardBreakdown { get; private set; }

        public int TotalFlips => FrontFlipCount + BackFlipCount;
        public long LiveRunCoins => CollectedCoins + StuntBonusCoins;
        public int EffectiveStageBestMeters => Math.Max(PreviousStageBestMeters, MaxDistanceMeters);

        public RunStatistics(string stageId = "countryside", string vehicleId = "jeep_default", int previousBestMeters = 0)
        {
            Reset(stageId, vehicleId, previousBestMeters);
        }

        public void Reset(string stageId, string vehicleId, int previousBestMeters)
        {
            RunTransactionId = Guid.NewGuid().ToString("N");
            StageId = string.IsNullOrWhiteSpace(stageId) ? "countryside" : stageId;
            VehicleId = string.IsNullOrWhiteSpace(vehicleId) ? "jeep_default" : vehicleId;
            CollectedCoins = 0L;
            StuntBonusCoins = 0L;
            CurrentDistanceMeters = 0;
            MaxDistanceMeters = 0;
            PreviousStageBestMeters = Math.Max(0, previousBestMeters);
            IsNewBestDistance = false;
            FuelCollectedCount = 0;
            TotalAirtimeSeconds = 0f;
            FrontFlipCount = 0;
            BackFlipCount = 0;
            RunDurationSeconds = 0f;
            CrashReason = CrashReason.None;
            RewardsCommitted = false;
            FinalRewardBreakdown = default;
        }

        public void AddCollectedCoins(int amount)
        {
            if (amount > 0)
            {
                CollectedCoins += amount;
            }
        }

        public void AddStuntBonus(int amount)
        {
            if (amount > 0)
            {
                StuntBonusCoins += amount;
            }
        }

        public void RecordFuelPickup()
        {
            FuelCollectedCount++;
        }

        public void RecordAirtime(float seconds)
        {
            if (seconds > 0f)
            {
                TotalAirtimeSeconds += seconds;
            }
        }

        public void RecordFrontFlip()
        {
            FrontFlipCount++;
        }

        public void RecordBackFlip()
        {
            BackFlipCount++;
        }

        public void AddRunDuration(float deltaTime)
        {
            if (deltaTime > 0f)
            {
                RunDurationSeconds += deltaTime;
            }
        }

        public void UpdateDistance(int currentMeters, int maxMeters, bool isNewBest)
        {
            CurrentDistanceMeters = currentMeters;
            MaxDistanceMeters = Math.Max(MaxDistanceMeters, maxMeters);
            if (isNewBest)
            {
                IsNewBestDistance = true;
            }
        }

        public void SetCrashReason(CrashReason reason)
        {
            if (CrashReason == CrashReason.None && reason != CrashReason.None)
            {
                CrashReason = reason;
            }
        }

        public void MarkRewardsCommitted(RunRewardBreakdown breakdown)
        {
            FinalRewardBreakdown = breakdown;
            RewardsCommitted = true;
        }
    }
}
