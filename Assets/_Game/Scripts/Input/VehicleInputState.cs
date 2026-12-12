using UnityEngine;

namespace HillRacing.Input
{
    public readonly struct VehicleInputState
    {
        public const float InputDeadzone = 0.01f;

        public float Throttle { get; }
        public float Brake { get; }
        public bool ResetRequested { get; }

        public bool HasThrottle => Throttle > InputDeadzone;
        public bool HasBrake => Brake > InputDeadzone;
        public bool HasBothPedals => HasThrottle && HasBrake;

        public VehicleInputState(float throttle, float brake, bool resetRequested = false)
        {
            Throttle = Clamp01(throttle);
            Brake = Clamp01(brake);
            ResetRequested = resetRequested;
        }

        public static VehicleInputState Empty => new VehicleInputState(0f, 0f, false);

        private static float Clamp01(float value)
        {
            if (float.IsNaN(value) || value <= InputDeadzone)
            {
                return 0f;
            }

            return value >= 1f ? 1f : value;
        }
    }
}
