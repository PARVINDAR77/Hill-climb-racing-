using System;
using UnityEngine;

namespace HillRacing.Gameplay
{
    /// <summary>
    /// Simulation-time vehicle fuel manager (independent of rendered frame rate).
    /// Supports configurable base & throttle drain, pause gating, low-fuel warning,
    /// refill clamping, and coasting exhaustion grace before triggering out-of-fuel end.
    /// </summary>
    public sealed class FuelController
    {
        private float maxFuel = 100f;
        private float currentFuel = 100f;
        private float baseDrainPerSecond = 2.4f;
        private float throttleDrainPerSecond = 2.6f;
        private float lowFuelThresholdNormalized = 0.25f;
        private float exhaustionGraceSeconds = 2.2f;
        private float exhaustionTimer;
        private bool lowFuelTriggered;
        private bool exhaustionNotified;

        public float MaxFuel => maxFuel;
        public float CurrentFuel => currentFuel;
        public float NormalizedFuel => maxFuel > 0.001f ? Mathf.Clamp01(currentFuel / maxFuel) : 0f;
        public bool IsLowFuel => NormalizedFuel <= lowFuelThresholdNormalized && currentFuel > 0f;
        public bool IsEmpty => currentFuel <= 0.001f;
        public bool IsExhausted => exhaustionNotified;

        public event Action<float, float> FuelChanged;
        public event Action LowFuelWarningTriggered;
        public event Action FuelExhausted;

        public void Initialize(
            float capacity,
            float baseDrain,
            float throttleDrain,
            float lowThreshold01 = 0.25f,
            float outOfFuelGraceSec = 2.2f)
        {
            maxFuel = Mathf.Max(10f, capacity);
            currentFuel = maxFuel;
            baseDrainPerSecond = Mathf.Max(0.05f, baseDrain);
            throttleDrainPerSecond = Mathf.Max(0f, throttleDrain);
            lowFuelThresholdNormalized = Mathf.Clamp(lowThreshold01, 0.05f, 0.5f);
            exhaustionGraceSeconds = Mathf.Clamp(outOfFuelGraceSec, 0.25f, 6.0f);
            exhaustionTimer = 0f;
            lowFuelTriggered = false;
            exhaustionNotified = false;

            FuelChanged?.Invoke(currentFuel, NormalizedFuel);
        }

        public void Step(float deltaTime, float throttle01, float vehicleSpeedMagnitude, bool isPlaying)
        {
            if (!isPlaying || deltaTime <= 0f || exhaustionNotified)
            {
                return;
            }

            if (currentFuel > 0f)
            {
                float drain = (baseDrainPerSecond + (throttleDrainPerSecond * Mathf.Clamp01(throttle01))) * deltaTime;
                currentFuel = Mathf.Max(0f, currentFuel - drain);
                FuelChanged?.Invoke(currentFuel, NormalizedFuel);

                if (!lowFuelTriggered && NormalizedFuel <= lowFuelThresholdNormalized)
                {
                    lowFuelTriggered = true;
                    LowFuelWarningTriggered?.Invoke();
                }

                return;
            }

            // Fuel is empty: allow brief realistic coasting unless stopped, then declare exhaustion.
            exhaustionTimer += deltaTime;
            if (vehicleSpeedMagnitude < 0.35f || exhaustionTimer >= exhaustionGraceSeconds)
            {
                exhaustionNotified = true;
                FuelExhausted?.Invoke();
            }
        }

        public float Refill(float amount)
        {
            if (amount <= 0f)
            {
                return 0f;
            }

            float before = currentFuel;
            currentFuel = Mathf.Min(maxFuel, currentFuel + amount);
            exhaustionTimer = 0f;
            exhaustionNotified = false;

            if (NormalizedFuel > lowFuelThresholdNormalized)
            {
                lowFuelTriggered = false;
            }

            FuelChanged?.Invoke(currentFuel, NormalizedFuel);
            return currentFuel - before;
        }
    }
}
