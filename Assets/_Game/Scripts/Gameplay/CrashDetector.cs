using System;
using UnityEngine;

namespace HillRacing.Gameplay
{
    /// <summary>
    /// Evaluates run-ending crash conditions with spawn grace period, overturn timer,
    /// invalid world Y guard, and duplicate-crash prevention.
    /// </summary>
    public sealed class CrashDetector
    {
        private readonly float spawnGraceSeconds;
        private readonly float overturnAngleDegrees;
        private readonly float overturnGraceSeconds;
        private readonly float minValidWorldY;

        private float elapsedSinceStart;
        private float overturnedTimer;
        private bool hasCrashed;

        public bool HasCrashed => hasCrashed;
        public CrashReason ActiveCrashReason { get; private set; }
        public float OverturnedTimer => overturnedTimer;

        public event Action<CrashReason> CrashDetected;

        public CrashDetector(
            float spawnGrace = 0.75f,
            float overturnAngle = 125f,
            float overturnDuration = 1.65f,
            float minWorldY = -65f)
        {
            spawnGraceSeconds = Mathf.Max(0f, spawnGrace);
            overturnAngleDegrees = Mathf.Clamp(overturnAngle, 95f, 170f);
            overturnGraceSeconds = Mathf.Clamp(overturnDuration, 0.4f, 5.0f);
            minValidWorldY = minWorldY;
        }

        public void Reset()
        {
            elapsedSinceStart = 0f;
            overturnedTimer = 0f;
            hasCrashed = false;
            ActiveCrashReason = CrashReason.None;
        }

        public bool ReportHeadImpact(float impactSpeed, float fatalThreshold)
        {
            if (hasCrashed || elapsedSinceStart < spawnGraceSeconds)
            {
                return false;
            }

            if (impactSpeed < Mathf.Max(0f, fatalThreshold))
            {
                return false;
            }

            return TriggerCrash(CrashReason.DriverHeadImpact);
        }

        public bool ReportFuelExhausted()
        {
            return TriggerCrash(CrashReason.OutOfFuel);
        }

        public void Step(
            float chassisAngleSignedDegrees,
            float vehicleSpeedMagnitude,
            float chassisWorldY,
            bool isAnyWheelGrounded,
            float deltaTime,
            bool isPlaying)
        {
            if (!isPlaying || hasCrashed || deltaTime <= 0f)
            {
                return;
            }

            elapsedSinceStart += deltaTime;

            if (chassisWorldY < minValidWorldY)
            {
                TriggerCrash(CrashReason.OutOfBounds);
                return;
            }

            if (elapsedSinceStart < spawnGraceSeconds)
            {
                return;
            }

            bool isInverted = Mathf.Abs(chassisAngleSignedDegrees) >= overturnAngleDegrees;
            if (isInverted && !isAnyWheelGrounded && vehicleSpeedMagnitude < 2.2f)
            {
                overturnedTimer += deltaTime;
                if (overturnedTimer >= overturnGraceSeconds)
                {
                    TriggerCrash(CrashReason.Overturned);
                }
            }
            else
            {
                overturnedTimer = Mathf.Max(0f, overturnedTimer - (deltaTime * 2f));
            }
        }

        public bool TriggerCrash(CrashReason reason)
        {
            if (hasCrashed || reason == CrashReason.None)
            {
                return false;
            }

            hasCrashed = true;
            ActiveCrashReason = reason;
            CrashDetected?.Invoke(reason);
            return true;
        }
    }
}
