using System;
using UnityEngine;

namespace HillRacing.Gameplay
{
    /// <summary>
    /// Tracks monotonic forward run distance with floating-origin support and stage-record detection.
    /// Driving in reverse never increases recorded max distance.
    /// </summary>
    public sealed class DistanceTracker
    {
        private double startWorldX;
        private double worldOriginOffsetX;
        private float worldUnitsPerMeter = 1.0f;
        private int previousStageBestMeters;
        private bool announcedNewBest;

        public float CurrentForwardDistanceMeters { get; private set; }
        public float MaxForwardDistanceMeters { get; private set; }
        public int CurrentDistanceMetersInt => Mathf.FloorToInt(Mathf.Max(0f, CurrentForwardDistanceMeters));
        public int MaxDistanceMetersInt => Mathf.FloorToInt(Mathf.Max(0f, MaxForwardDistanceMeters));
        public int StageBestMeters => Math.Max(previousStageBestMeters, MaxDistanceMetersInt);
        public bool IsNewBestDistance =>
            previousStageBestMeters > 0
                ? MaxDistanceMetersInt > previousStageBestMeters
                : MaxDistanceMetersInt >= 50;

        public event Action<int, int, bool> DistanceChanged;
        public event Action<int> NewBestDistanceReached;

        public void Initialize(double initialWorldX, float unitsPerMeter, int stageBestMeters)
        {
            startWorldX = initialWorldX;
            worldOriginOffsetX = 0.0;
            worldUnitsPerMeter = Mathf.Max(0.1f, unitsPerMeter);
            previousStageBestMeters = Math.Max(0, stageBestMeters);
            CurrentForwardDistanceMeters = 0f;
            MaxForwardDistanceMeters = 0f;
            announcedNewBest = false;
        }

        public void ApplyWorldOriginShift(double deltaX)
        {
            worldOriginOffsetX += deltaX;
        }

        public void UpdateFromUnityX(float currentUnityX)
        {
            double logicalX = currentUnityX + worldOriginOffsetX;
            double rawForwardUnits = logicalX - startWorldX;
            float forwardMeters = (float)(rawForwardUnits / worldUnitsPerMeter);

            int prevCurrentInt = CurrentDistanceMetersInt;
            int prevMaxInt = MaxDistanceMetersInt;

            CurrentForwardDistanceMeters = Mathf.Max(0f, forwardMeters);
            if (CurrentForwardDistanceMeters > MaxForwardDistanceMeters)
            {
                MaxForwardDistanceMeters = CurrentForwardDistanceMeters;
            }

            int nowCurrentInt = CurrentDistanceMetersInt;
            int nowMaxInt = MaxDistanceMetersInt;

            bool hitNewBestNow = !announcedNewBest && previousStageBestMeters > 0 && nowMaxInt > previousStageBestMeters;
            if (hitNewBestNow)
            {
                announcedNewBest = true;
                NewBestDistanceReached?.Invoke(nowMaxInt);
            }

            if (nowCurrentInt != prevCurrentInt || nowMaxInt != prevMaxInt)
            {
                DistanceChanged?.Invoke(nowCurrentInt, nowMaxInt, IsNewBestDistance);
            }
        }
    }
}
