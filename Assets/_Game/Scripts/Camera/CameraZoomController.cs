using HillRacing.Configuration;
using UnityEngine;

namespace HillRacing.Camera
{
    /// <summary>
    /// Pure C# dynamic orthographic zoom controller.
    /// Filters vehicle speed to suppress wheel jitter, distinguishes genuine jumps from brief
    /// bump hops via airborne threshold + grounded grace period, and smoothly blends landing recovery.
    /// </summary>
    public sealed class CameraZoomController
    {
        private float currentOrthographicSize;
        private float zoomVelocity;
        private float filteredSpeed;
        private float airborneTimer;
        private float groundedTimer;
        private float airborneBlend;
        private bool isSustainedAirborne;

        public float CurrentOrthographicSize => currentOrthographicSize;
        public float FilteredSpeed => filteredSpeed;
        public float AirborneBlend => airborneBlend;
        public bool IsSustainedAirborne => isSustainedAirborne;

        public CameraZoomController(float initialSize = 5.5f)
        {
            currentOrthographicSize = initialSize;
        }

        public void Reset(CameraConfig config)
        {
            currentOrthographicSize = config != null ? config.DefaultOrthographicSize : 5.5f;
            zoomVelocity = 0f;
            filteredSpeed = 0f;
            airborneTimer = 0f;
            groundedTimer = 0f;
            airborneBlend = 0f;
            isSustainedAirborne = false;
        }

        public float Step(
            CameraConfig config,
            float vehicleSpeedMagnitude,
            bool isRawAirborne,
            float heightAboveGround,
            float terrainVariationHint01,
            float deltaTime)
        {
            if (config == null)
            {
                return currentOrthographicSize;
            }

            float dt = Mathf.Max(0.0001f, deltaTime);

            // Low-pass filter speed so suspension bumps never cause zoom oscillation.
            float speedAlpha = 1f - Mathf.Exp(-Mathf.Max(0.5f, config.SpeedFilterRate) * dt);
            filteredSpeed = Mathf.Lerp(filteredSpeed, Mathf.Max(0f, vehicleSpeedMagnitude), speedAlpha);

            // Hysteresis state machine separating genuine jumps from brief suspension contact flicker.
            if (isRawAirborne)
            {
                groundedTimer = 0f;
                airborneTimer += dt;
                if (airborneTimer >= config.AirborneTrackingThreshold)
                {
                    isSustainedAirborne = true;
                }
            }
            else
            {
                airborneTimer = 0f;
                if (isSustainedAirborne)
                {
                    groundedTimer += dt;
                    if (groundedTimer >= config.GroundedGracePeriod)
                    {
                        isSustainedAirborne = false;
                    }
                }
            }

            float targetAirBlend = isSustainedAirborne
                ? Mathf.Clamp01(0.45f + (Mathf.Max(0f, heightAboveGround) / 6f))
                : 0f;

            float blendRate = isSustainedAirborne
                ? (1f / Mathf.Max(0.15f, config.ZoomDampingTime))
                : (1f / Mathf.Max(0.15f, config.LandingRecoveryDuration));

            airborneBlend = Mathf.MoveTowards(airborneBlend, targetAirBlend, blendRate * dt);

            float speedRatio = Mathf.Clamp01(filteredSpeed / Mathf.Max(1f, config.ZoomSpeedReference));
            float speedZoom = config.EvaluateCurveSafe(config.SpeedZoomCurve, speedRatio) * config.MaxSpeedZoomAddition;
            float airZoom = airborneBlend * config.MaxAirborneZoomAddition;
            float terrainZoom = Mathf.Clamp01(terrainVariationHint01) * config.TerrainAwareZoomWeight;

            float desiredSize = Mathf.Clamp(
                config.DefaultOrthographicSize + speedZoom + airZoom + terrainZoom,
                config.MinOrthographicSize,
                config.MaxOrthographicSize);

            currentOrthographicSize = Mathf.SmoothDamp(
                currentOrthographicSize,
                desiredSize,
                ref zoomVelocity,
                Mathf.Max(0.05f, config.ZoomDampingTime),
                Mathf.Infinity,
                dt);

            currentOrthographicSize = Mathf.Clamp(currentOrthographicSize, config.MinOrthographicSize, config.MaxOrthographicSize);
            return currentOrthographicSize;
        }
    }
}
