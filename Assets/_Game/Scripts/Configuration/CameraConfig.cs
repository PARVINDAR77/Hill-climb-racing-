using UnityEngine;

namespace HillRacing.Configuration
{
    [CreateAssetMenu(fileName = "Camera_Config", menuName = "Hill Racing/Camera/Camera Config")]
    public sealed class CameraConfig : ScriptableObject
    {
        [Header("Basic Camera")]
        [SerializeField] [Min(2f)] private float defaultOrthographicSize = 5.5f;
        [SerializeField] [Min(2f)] private float minOrthographicSize = 4.5f;
        [SerializeField] [Min(3f)] private float maxOrthographicSize = 7.5f;
        [SerializeField] private float cameraZ = -10f;
        [SerializeField] [Range(0.20f, 0.45f)] private float forwardViewportX = 0.32f;
        [SerializeField] [Range(0.30f, 0.50f)] private float stationaryViewportX = 0.38f;
        [SerializeField] [Range(0.50f, 0.72f)] private float reverseViewportX = 0.62f;
        [SerializeField] [Range(0.30f, 0.60f)] private float vehicleViewportY = 0.45f;

        [Header("Following & Dead Zone")]
        [SerializeField] [Range(0.02f, 1.5f)] private float horizontalDampingTime = 0.25f;
        [SerializeField] [Range(0.02f, 1.5f)] private float verticalDampingTime = 0.35f;
        [SerializeField] [Range(0f, 3f)] private float deadZoneWidth = 0.70f;
        [SerializeField] [Range(0f, 3f)] private float deadZoneHeight = 0.55f;
        [SerializeField] [Min(0.5f)] private float maxTrackingErrorX = 3.5f;
        [SerializeField] [Min(0.5f)] private float maxTrackingErrorY = 3.0f;

        [Header("Horizontal Look-Ahead")]
        [SerializeField] [Min(0f)] private float baseLookAhead = 3.0f;
        [SerializeField] [Min(0f)] private float maxLookAhead = 5.0f;
        [SerializeField] [Min(1f)] private float lookAheadSpeedReference = 12f;
        [SerializeField] private AnimationCurve lookAheadSpeedCurve = DefaultSpeedCurve();
        [SerializeField] [Min(0.05f)] private float directionChangeThreshold = 0.85f;
        [SerializeField] [Range(0f, 1f)] private float reverseLookAheadFactor = 0.70f;
        [SerializeField] [Range(0.05f, 1.5f)] private float lookAheadDampingTime = 0.40f;

        [Header("Dynamic Zoom")]
        [SerializeField] [Min(1f)] private float zoomSpeedReference = 14f;
        [SerializeField] private AnimationCurve speedZoomCurve = DefaultSpeedCurve();
        [SerializeField] [Range(0f, 3f)] private float maxSpeedZoomAddition = 1.0f;
        [SerializeField] [Range(0.05f, 2f)] private float zoomDampingTime = 0.50f;
        [SerializeField] [Range(0f, 3f)] private float maxAirborneZoomAddition = 1.0f;
        [SerializeField] [Range(0f, 1.5f)] private float terrainAwareZoomWeight = 0.45f;
        [SerializeField] [Range(0.5f, 15f)] private float speedFilterRate = 4.5f;

        [Header("Airborne & Landing Behaviour")]
        [SerializeField] [Range(0.05f, 1f)] private float airborneTrackingThreshold = 0.22f;
        [SerializeField] [Range(0.02f, 0.5f)] private float groundedGracePeriod = 0.12f;
        [SerializeField] [Range(0.1f, 1f)] private float airborneVerticalInfluence = 0.65f;
        [SerializeField] [Range(0.1f, 2f)] private float landingRecoveryDuration = 0.45f;
        [SerializeField] private bool enableCameraShake;

        [Header("Terrain-Aware Framing")]
        [SerializeField] [Range(2, 8)] private int terrainSampleCount = 4;
        [SerializeField] [Range(4f, 30f)] private float terrainLookAheadSpan = 14f;
        [SerializeField] [Range(0f, 0.8f)] private float terrainVerticalInfluence = 0.28f;
        [SerializeField] [Range(-2f, 4f)] private float maxVerticalTerrainBias = 1.8f;

        public float DefaultOrthographicSize => defaultOrthographicSize;
        public float MinOrthographicSize => minOrthographicSize;
        public float MaxOrthographicSize => maxOrthographicSize;
        public float CameraZ => cameraZ;
        public float ForwardViewportX => forwardViewportX;
        public float StationaryViewportX => stationaryViewportX;
        public float ReverseViewportX => reverseViewportX;
        public float VehicleViewportY => vehicleViewportY;

        public float HorizontalDampingTime => horizontalDampingTime;
        public float VerticalDampingTime => verticalDampingTime;
        public float DeadZoneWidth => deadZoneWidth;
        public float DeadZoneHeight => deadZoneHeight;
        public float MaxTrackingErrorX => maxTrackingErrorX;
        public float MaxTrackingErrorY => maxTrackingErrorY;

        public float BaseLookAhead => baseLookAhead;
        public float MaxLookAhead => maxLookAhead;
        public float LookAheadSpeedReference => lookAheadSpeedReference;
        public AnimationCurve LookAheadSpeedCurve => lookAheadSpeedCurve;
        public float DirectionChangeThreshold => directionChangeThreshold;
        public float ReverseLookAheadFactor => reverseLookAheadFactor;
        public float LookAheadDampingTime => lookAheadDampingTime;

        public float ZoomSpeedReference => zoomSpeedReference;
        public AnimationCurve SpeedZoomCurve => speedZoomCurve;
        public float MaxSpeedZoomAddition => maxSpeedZoomAddition;
        public float ZoomDampingTime => zoomDampingTime;
        public float MaxAirborneZoomAddition => maxAirborneZoomAddition;
        public float TerrainAwareZoomWeight => terrainAwareZoomWeight;
        public float SpeedFilterRate => speedFilterRate;

        public float AirborneTrackingThreshold => airborneTrackingThreshold;
        public float GroundedGracePeriod => groundedGracePeriod;
        public float AirborneVerticalInfluence => airborneVerticalInfluence;
        public float LandingRecoveryDuration => landingRecoveryDuration;
        public bool EnableCameraShake => enableCameraShake;

        public int TerrainSampleCount => terrainSampleCount;
        public float TerrainLookAheadSpan => terrainLookAheadSpan;
        public float TerrainVerticalInfluence => terrainVerticalInfluence;
        public float MaxVerticalTerrainBias => maxVerticalTerrainBias;

        public float EvaluateCurveSafe(AnimationCurve curve, float t01)
        {
            float t = Mathf.Clamp01(t01);
            if (curve == null || curve.length == 0)
            {
                return t;
            }

            return Mathf.Clamp01(curve.Evaluate(t));
        }

        public bool Validate(out string errorMessage)
        {
            if (minOrthographicSize <= 0.5f)
            {
                errorMessage = "MinOrthographicSize must be > 0.5.";
                return false;
            }

            if (defaultOrthographicSize < minOrthographicSize || defaultOrthographicSize > maxOrthographicSize)
            {
                errorMessage = "DefaultOrthographicSize must lie within [MinOrthographicSize, MaxOrthographicSize].";
                return false;
            }

            if (maxOrthographicSize <= minOrthographicSize)
            {
                errorMessage = "MaxOrthographicSize must be greater than MinOrthographicSize.";
                return false;
            }

            if (forwardViewportX <= 0.05f || forwardViewportX >= 0.95f ||
                stationaryViewportX <= 0.05f || stationaryViewportX >= 0.95f ||
                reverseViewportX <= 0.05f || reverseViewportX >= 0.95f ||
                vehicleViewportY <= 0.1f || vehicleViewportY >= 0.9f)
            {
                errorMessage = "Viewport framing coordinates must stay safely within the visible viewport.";
                return false;
            }

            if (horizontalDampingTime <= 0f || verticalDampingTime <= 0f || lookAheadDampingTime <= 0f || zoomDampingTime <= 0f)
            {
                errorMessage = "Camera damping times must be strictly positive.";
                return false;
            }

            if (deadZoneWidth < 0f || deadZoneHeight < 0f)
            {
                errorMessage = "Dead zone dimensions must be non-negative.";
                return false;
            }

            if (maxTrackingErrorX <= 0f || maxTrackingErrorY <= 0f)
            {
                errorMessage = "Max tracking error bounds must be strictly positive.";
                return false;
            }

            if (baseLookAhead < 0f || maxLookAhead < baseLookAhead)
            {
                errorMessage = "MaxLookAhead must be >= BaseLookAhead >= 0.";
                return false;
            }

            if (directionChangeThreshold <= 0f || lookAheadSpeedReference <= 0f || zoomSpeedReference <= 0f)
            {
                errorMessage = "Speed references and direction thresholds must be strictly positive.";
                return false;
            }

            if (maxSpeedZoomAddition < 0f || maxAirborneZoomAddition < 0f || terrainAwareZoomWeight < 0f)
            {
                errorMessage = "Zoom additions and weights must be non-negative.";
                return false;
            }

            if (airborneTrackingThreshold < 0f || groundedGracePeriod < 0f || landingRecoveryDuration <= 0f)
            {
                errorMessage = "Airborne/landing timing values are invalid.";
                return false;
            }

            if (terrainSampleCount < 1 || terrainLookAheadSpan <= 0f)
            {
                errorMessage = "Terrain-aware sample count and look-ahead span must be positive.";
                return false;
            }

            errorMessage = string.Empty;
            return true;
        }

        public static CameraConfig CreateRuntimeInstance(
            float defaultSize = 5.5f,
            float minSize = 4.5f,
            float maxSize = 7.5f,
            float baseLookAhead = 3.0f,
            float maxLookAhead = 5.0f,
            float forwardViewportX = 0.32f,
            float vehicleViewportY = 0.45f)
        {
            CameraConfig cfg = CreateInstance<CameraConfig>();
            cfg.defaultOrthographicSize = defaultSize;
            cfg.minOrthographicSize = minSize;
            cfg.maxOrthographicSize = maxSize;
            cfg.baseLookAhead = baseLookAhead;
            cfg.maxLookAhead = maxLookAhead;
            cfg.forwardViewportX = forwardViewportX;
            cfg.vehicleViewportY = vehicleViewportY;
            cfg.lookAheadSpeedCurve = DefaultSpeedCurve();
            cfg.speedZoomCurve = DefaultSpeedCurve();
            return cfg;
        }

        private static AnimationCurve DefaultSpeedCurve()
        {
            return new AnimationCurve(
                new Keyframe(0f, 0f),
                new Keyframe(0.35f, 0.25f),
                new Keyframe(0.75f, 0.80f),
                new Keyframe(1f, 1f));
        }

        private void OnValidate()
        {
            minOrthographicSize = Mathf.Max(2f, minOrthographicSize);
            maxOrthographicSize = Mathf.Max(minOrthographicSize + 0.5f, maxOrthographicSize);
            defaultOrthographicSize = Mathf.Clamp(defaultOrthographicSize, minOrthographicSize, maxOrthographicSize);
            horizontalDampingTime = Mathf.Max(0.02f, horizontalDampingTime);
            verticalDampingTime = Mathf.Max(0.02f, verticalDampingTime);
            lookAheadDampingTime = Mathf.Max(0.05f, lookAheadDampingTime);
            zoomDampingTime = Mathf.Max(0.05f, zoomDampingTime);
            baseLookAhead = Mathf.Max(0f, baseLookAhead);
            maxLookAhead = Mathf.Max(baseLookAhead, maxLookAhead);
            landingRecoveryDuration = Mathf.Max(0.05f, landingRecoveryDuration);
        }
    }
}
