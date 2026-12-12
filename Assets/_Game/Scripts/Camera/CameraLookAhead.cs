using HillRacing.Configuration;
using UnityEngine;

namespace HillRacing.Camera
{
    public enum CameraTravelDirection
    {
        Stationary = 0,
        Forward = 1,
        Reverse = -1
    }

    /// <summary>
    /// Pure C# horizontal look-ahead and viewport-framing calculator.
    /// Computes smooth forward, stationary, and reverse offsets based on vehicle speed
    /// and actual viewport width without direction flickering.
    /// </summary>
    public sealed class CameraLookAhead
    {
        private CameraTravelDirection travelDirection = CameraTravelDirection.Forward;
        private float currentLookAheadOffset;
        private float lookAheadVelocity;
        private float currentViewportX;
        private float viewportVelocity;

        public CameraTravelDirection TravelDirection => travelDirection;
        public float CurrentLookAheadOffset => currentLookAheadOffset;
        public float CurrentViewportX => currentViewportX;

        public CameraLookAhead(float initialViewportX = 0.32f, float initialLookAhead = 0f)
        {
            currentViewportX = initialViewportX;
            currentLookAheadOffset = initialLookAhead;
        }

        public void Reset(CameraConfig config)
        {
            travelDirection = CameraTravelDirection.Forward;
            currentLookAheadOffset = config != null ? config.BaseLookAhead * 0.5f : 0f;
            lookAheadVelocity = 0f;
            currentViewportX = config != null ? config.ForwardViewportX : 0.32f;
            viewportVelocity = 0f;
        }

        /// <summary>
        /// Updates horizontal look-ahead and returns total desired camera X offset relative to the vehicle.
        /// </summary>
        public float Step(
            CameraConfig config,
            float horizontalVelocity,
            float orthographicSize,
            float aspectRatio,
            float deltaTime)
        {
            if (config == null)
            {
                return 0f;
            }

            float dt = Mathf.Max(0.0001f, deltaTime);
            float threshold = config.DirectionChangeThreshold;
            float absVel = Mathf.Abs(horizontalVelocity);

            // Hysteresis prevents direction flicker while creeping or settling on slopes.
            if (horizontalVelocity > threshold)
            {
                travelDirection = CameraTravelDirection.Forward;
            }
            else if (horizontalVelocity < -threshold)
            {
                travelDirection = CameraTravelDirection.Reverse;
            }
            else if (absVel < threshold * 0.35f)
            {
                travelDirection = CameraTravelDirection.Stationary;
            }

            float speedRatio = Mathf.Clamp01(absVel / Mathf.Max(0.5f, config.LookAheadSpeedReference));
            float speedCurveValue = config.EvaluateCurveSafe(config.LookAheadSpeedCurve, speedRatio);

            float targetLookAhead;
            float targetViewportX;

            if (travelDirection == CameraTravelDirection.Reverse)
            {
                float mag = Mathf.Lerp(config.BaseLookAhead, config.MaxLookAhead, speedCurveValue) * config.ReverseLookAheadFactor;
                targetLookAhead = -mag;
                targetViewportX = config.ReverseViewportX;
            }
            else if (travelDirection == CameraTravelDirection.Stationary)
            {
                targetLookAhead = config.BaseLookAhead * 0.35f;
                targetViewportX = config.StationaryViewportX;
            }
            else
            {
                targetLookAhead = Mathf.Lerp(config.BaseLookAhead, config.MaxLookAhead, speedCurveValue);
                targetViewportX = config.ForwardViewportX;
            }

            float dampTime = Mathf.Max(0.05f, config.LookAheadDampingTime);
            currentLookAheadOffset = Mathf.SmoothDamp(currentLookAheadOffset, targetLookAhead, ref lookAheadVelocity, dampTime, Mathf.Infinity, dt);
            currentViewportX = Mathf.SmoothDamp(currentViewportX, targetViewportX, ref viewportVelocity, dampTime, Mathf.Infinity, dt);

            return ComputeTotalHorizontalOffset(currentLookAheadOffset, currentViewportX, orthographicSize, aspectRatio);
        }

        /// <summary>
        /// Computes camera world X offset so the vehicle rests near targetViewportX (0 = left, 1 = right)
        /// plus dynamic look-ahead while keeping the vehicle comfortably inside the visible screen.
        /// </summary>
        public static float ComputeTotalHorizontalOffset(
            float lookAheadWorldUnits,
            float normalizedViewportX,
            float orthographicSize,
            float aspectRatio)
        {
            float safeAspect = Mathf.Max(0.8f, aspectRatio);
            float viewWidth = 2f * Mathf.Max(1f, orthographicSize) * safeAspect;
            // Placing camera right of vehicle shifts vehicle left of screen center (viewportX < 0.5).
            float framingOffset = (0.5f - Mathf.Clamp(normalizedViewportX, 0.15f, 0.85f)) * viewWidth;
            // Clamp total offset so vehicle always stays within [18% .. 82%] horizontally on any aspect ratio.
            float maxSafeOffset = viewWidth * 0.32f;
            return Mathf.Clamp(framingOffset + (lookAheadWorldUnits * 0.45f), -maxSafeOffset, maxSafeOffset);
        }

        public static float ComputeVerticalCompositionOffset(float normalizedViewportY, float orthographicSize)
        {
            float viewHeight = 2f * Mathf.Max(1f, orthographicSize);
            // Placing camera slightly above vehicle shifts vehicle below center (viewportY < 0.5).
            return (0.5f - Mathf.Clamp(normalizedViewportY, 0.20f, 0.80f)) * viewHeight;
        }
    }
}
