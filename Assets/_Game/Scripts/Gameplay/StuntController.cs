using System;
using HillRacing.Configuration;
using HillRacing.Economy;
using UnityEngine;

namespace HillRacing.Gameplay
{
    public enum StuntType
    {
        Airtime = 0,
        FrontFlip = 1,
        BackFlip = 2
    }

    public readonly struct StuntAward
    {
        public readonly StuntType Type;
        public readonly int BonusCoins;
        public readonly string Label;
        public readonly float MetricValue;

        public StuntAward(StuntType type, int bonusCoins, string label, float metricValue)
        {
            Type = type;
            BonusCoins = bonusCoins;
            Label = label;
            MetricValue = metricValue;
        }
    }

    /// <summary>
    /// Tracks continuous airborne duration and unwrapped chassis rotation via Mathf.DeltaAngle
    /// so +/-180 degree wrapping never produces false flips.
    /// Awards flips upon safe landing (or mid-air per full 360 rotation with dedup counter) and airtime on clean landing.
    /// </summary>
    public sealed class StuntController
    {
        private readonly EconomyConfig economyConfig;
        private readonly float minAirtimeSeconds;
        private readonly float flipThresholdDegrees;

        private bool isTrackingAirborne;
        private float currentAirborneSeconds;
        private float lastChassisAngleDeg;
        private float accumulatedUnwrappedRotationDeg;
        private int pendingFrontFlips;
        private int pendingBackFlips;

        public bool IsAirborne => isTrackingAirborne;
        public float CurrentAirborneSeconds => currentAirborneSeconds;
        public float AccumulatedRotationDegrees => accumulatedUnwrappedRotationDeg;

        public event Action<StuntAward> StuntAwarded;
        public event Action<StuntType, int> MidAirFlipCompleted;

        public StuntController(
            EconomyConfig economy = null,
            float minAirtime = 1.0f,
            float flipDegrees = 320f)
        {
            economyConfig = economy;
            minAirtimeSeconds = Mathf.Max(0.4f, minAirtime);
            flipThresholdDegrees = Mathf.Clamp(flipDegrees, 270f, 360f);
        }

        public void Reset(float initialChassisAngleDeg = 0f)
        {
            isTrackingAirborne = false;
            currentAirborneSeconds = 0f;
            lastChassisAngleDeg = initialChassisAngleDeg;
            accumulatedUnwrappedRotationDeg = 0f;
            pendingFrontFlips = 0;
            pendingBackFlips = 0;
        }

        public void CancelActiveStunts()
        {
            // Crashed before landing safely -> discard pending uncommitted air stunts.
            isTrackingAirborne = false;
            currentAirborneSeconds = 0f;
            accumulatedUnwrappedRotationDeg = 0f;
            pendingFrontFlips = 0;
            pendingBackFlips = 0;
        }

        public void Step(bool isAirborne, float chassisAngleDeg, float deltaTime, bool isPlaying)
        {
            if (!isPlaying || deltaTime <= 0f)
            {
                return;
            }

            if (isAirborne)
            {
                if (!isTrackingAirborne)
                {
                    isTrackingAirborne = true;
                    currentAirborneSeconds = 0f;
                    accumulatedUnwrappedRotationDeg = 0f;
                    pendingFrontFlips = 0;
                    pendingBackFlips = 0;
                    lastChassisAngleDeg = chassisAngleDeg;
                    return;
                }

                currentAirborneSeconds += deltaTime;
                float deltaAngle = Mathf.DeltaAngle(lastChassisAngleDeg, chassisAngleDeg);
                lastChassisAngleDeg = chassisAngleDeg;
                accumulatedUnwrappedRotationDeg += deltaAngle;

                // Counter-clockwise (+Z in Unity 2D facing right) = Back Flip.
                while (accumulatedUnwrappedRotationDeg >= flipThresholdDegrees)
                {
                    accumulatedUnwrappedRotationDeg -= 360f;
                    pendingBackFlips++;
                    MidAirFlipCompleted?.Invoke(StuntType.BackFlip, pendingBackFlips);
                }

                // Clockwise (-Z in Unity 2D facing right) = Front Flip.
                while (accumulatedUnwrappedRotationDeg <= -flipThresholdDegrees)
                {
                    accumulatedUnwrappedRotationDeg += 360f;
                    pendingFrontFlips++;
                    MidAirFlipCompleted?.Invoke(StuntType.FrontFlip, pendingFrontFlips);
                }

                return;
            }

            // Landed cleanly while still Playing -> commit earned air stunts once!
            if (isTrackingAirborne)
            {
                CommitLandedStunts();
                isTrackingAirborne = false;
                currentAirborneSeconds = 0f;
                accumulatedUnwrappedRotationDeg = 0f;
                pendingFrontFlips = 0;
                pendingBackFlips = 0;
            }

            lastChassisAngleDeg = chassisAngleDeg;
        }

        private void CommitLandedStunts()
        {
            int backFlipBonus = economyConfig != null ? economyConfig.BackFlipBonusCoins : 1000;
            int frontFlipBonus = economyConfig != null ? economyConfig.FrontFlipBonusCoins : 1000;

            for (int i = 0; i < pendingBackFlips; i++)
            {
                StuntAwarded?.Invoke(new StuntAward(StuntType.BackFlip, backFlipBonus, $"+{backFlipBonus} BACK FLIP!", 360f));
            }

            for (int i = 0; i < pendingFrontFlips; i++)
            {
                StuntAwarded?.Invoke(new StuntAward(StuntType.FrontFlip, frontFlipBonus, $"+{frontFlipBonus} FRONT FLIP!", -360f));
            }

            if (currentAirborneSeconds >= minAirtimeSeconds)
            {
                int airCoins = RewardCalculator.CalculateAirtimeBonus(economyConfig, currentAirborneSeconds);
                if (airCoins > 0)
                {
                    StuntAwarded?.Invoke(new StuntAward(StuntType.Airtime, airCoins, $"+{airCoins} AIR TIME!", currentAirborneSeconds));
                }
            }
        }
    }
}
