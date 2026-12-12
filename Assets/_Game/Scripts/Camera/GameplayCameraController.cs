using System;
using HillRacing.Configuration;
using HillRacing.Terrain.Queries;
using HillRacing.Terrain.Streaming;
using HillRacing.Vehicles;
using UnityEngine;

namespace HillRacing.Camera
{
    /// <summary>
    /// Primary Phase 5 custom orthographic gameplay camera controller.
    /// Coordinates smooth horizontal/vertical tracking, soft dead zones, speed-dependent look-ahead,
    /// terrain-aware vertical framing, dynamic speed/airborne zoom, landing recovery, and lockstep
    /// parallax environment updates in LateUpdate().
    /// </summary>
    public sealed class GameplayCameraController : MonoBehaviour
    {
        [Header("Configuration & References")]
        [SerializeField] private CameraConfig cameraConfig;
        [SerializeField] private UnityEngine.Camera managedCamera;
        [SerializeField] private CameraTargetProvider targetProvider;
        [SerializeField] private TerrainGenerator terrainGenerator;

        private CameraLookAhead lookAhead;
        private CameraZoomController zoomController;
        private TerrainAwareCamera terrainAware;
        private ITerrainQueryService queryServiceOverride;

        private Vector2 followAnchor;
        private float velocityX;
        private float velocityY;
        private float currentTerrainBias;
        private float terrainBiasVelocity;
        private bool hasInitializedPosition;
        private bool crashFocusActive;
        private float crashTargetOrthoSize = 3.15f;
        private float crashSmoothTime = 0.42f;
        private float crashZoomVelocity;

        public CameraConfig Config => cameraConfig;
        public UnityEngine.Camera ManagedCamera => managedCamera;
        public CameraTargetProvider TargetProvider => targetProvider;
        public bool IsCrashFocusActive => crashFocusActive;
        public float CurrentOrthographicSize => managedCamera != null ? managedCamera.orthographicSize : (zoomController != null ? zoomController.CurrentOrthographicSize : 5.5f);
        public float MaxConfiguredOrthographicSize => cameraConfig != null ? cameraConfig.MaxOrthographicSize : 7.5f;
        public float MaxConfiguredLookAhead => cameraConfig != null ? cameraConfig.MaxLookAhead : 5.0f;
        public float CurrentLookAheadOffset => lookAhead != null ? lookAhead.CurrentLookAheadOffset : 0f;
        public CameraTravelDirection TravelDirection => lookAhead != null ? lookAhead.TravelDirection : CameraTravelDirection.Forward;
        public bool IsAirborneTracking => zoomController != null && zoomController.IsSustainedAirborne;
        public float CurrentTerrainVerticalBias => currentTerrainBias;
        public Vector2 CurrentPosition => transform.position;
        public Vector2 VehicleViewportPosition { get; private set; } = new Vector2(0.32f, 0.45f);

        /// <summary>
        /// Invoked at the end of every camera update (including reset snaps) so parallax layers
        /// update in strict lockstep on the exact same frame with zero lag or jitter.
        /// Parameters: (cameraWorldPos, orthographicSize, aspectRatio, isTeleportReset).
        /// </summary>
        public event Action<Vector3, float, float, bool> CameraUpdated;

        public void ConfigureForTests(
            CameraConfig config,
            UnityEngine.Camera cam,
            CameraTargetProvider provider,
            ITerrainQueryService queryService = null)
        {
            cameraConfig = config;
            managedCamera = cam;
            targetProvider = provider;
            queryServiceOverride = queryService;
            EnsureSubsystems();
            ApplyInitialCameraProperties();
        }

        public void SetTerrainQueryService(ITerrainQueryService queryService)
        {
            queryServiceOverride = queryService;
        }

        public void SetVehicleTarget(VehicleController vehicle, bool snapImmediately = true)
        {
            EnsureSubsystems();

            if (targetProvider == null)
            {
                targetProvider = GetComponent<CameraTargetProvider>();
                if (targetProvider == null)
                {
                    targetProvider = gameObject.AddComponent<CameraTargetProvider>();
                }
            }

            targetProvider.SetVehicle(vehicle);

            if (snapImmediately)
            {
                SnapToTargetAndReset();
            }
        }

        public void SnapToTargetAndReset()
        {
            EnsureSubsystems();
            ApplyInitialCameraProperties();

            velocityX = 0f;
            velocityY = 0f;
            currentTerrainBias = 0f;
            terrainBiasVelocity = 0f;
            crashFocusActive = false;
            crashZoomVelocity = 0f;
            lookAhead.Reset(cameraConfig);
            zoomController.Reset(cameraConfig);

            float orthoSize = cameraConfig != null ? cameraConfig.DefaultOrthographicSize : 5.5f;
            float aspect = GetSafeAspect();
            float camZ = cameraConfig != null ? cameraConfig.CameraZ : -10f;

            if (managedCamera != null)
            {
                managedCamera.orthographic = true;
                managedCamera.orthographicSize = orthoSize;
            }

            Vector2 targetPos = targetProvider != null && targetProvider.HasValidTarget
                ? targetProvider.TargetPosition
                : Vector2.zero;

            followAnchor = targetPos;

            float hOffset = cameraConfig != null
                ? CameraLookAhead.ComputeTotalHorizontalOffset(lookAhead.CurrentLookAheadOffset, cameraConfig.ForwardViewportX, orthoSize, aspect)
                : 0f;
            float vOffset = cameraConfig != null
                ? CameraLookAhead.ComputeVerticalCompositionOffset(cameraConfig.VehicleViewportY, orthoSize)
                : 0f;

            Vector3 snapped = new Vector3(targetPos.x + hOffset, targetPos.y + vOffset, camZ);
            transform.SetPositionAndRotation(snapped, Quaternion.identity);
            hasInitializedPosition = true;

            UpdateViewportTelemetry(targetPos, snapped, orthoSize, aspect);
            CameraUpdated?.Invoke(snapped, orthoSize, aspect, true);
        }

        /// <summary>
        /// Smoothly zooms into a tight close-up centered on the crashed vehicle & driver
        /// during the 1-2 second post-crash dramatic pause before the snapshot clicks.
        /// </summary>
        public void BeginCrashFocus(float targetOrthoSize = 3.15f, float smoothTime = 0.42f)
        {
            crashFocusActive = true;
            crashTargetOrthoSize = Mathf.Clamp(targetOrthoSize, 2.2f, 5.2f);
            crashSmoothTime = Mathf.Clamp(smoothTime, 0.12f, 1.2f);
            crashZoomVelocity = 0f;
        }

        public void EndCrashFocus()
        {
            crashFocusActive = false;
            crashZoomVelocity = 0f;
        }

        /// <summary>
        /// Captures a clean world-only Texture2D snapshot (excluding ScreenSpaceOverlay HUD/pedals)
        /// tightly framed around the crashed vehicle & driver for the Game Over Polaroid card.
        /// Caller owns the returned Texture2D and must destroy it when no longer needed.
        /// </summary>
        public Texture2D CaptureCrashSnapshotTexture(int width = 560, int height = 376)
        {
            if (managedCamera == null)
            {
                return null;
            }

            int safeW = Mathf.Clamp(width, 128, 1024);
            int safeH = Mathf.Clamp(height, 128, 1024);

            Vector3 prevPos = transform.position;
            Quaternion prevRot = transform.rotation;
            float prevOrtho = managedCamera.orthographicSize;
            RenderTexture prevCamTarget = managedCamera.targetTexture;
            RenderTexture prevActiveRt = RenderTexture.active;

            RenderTexture tempRt = RenderTexture.GetTemporary(safeW, safeH, 24, RenderTextureFormat.ARGB32);
            Texture2D snapshot = null;

            try
            {
                float snapOrtho = Mathf.Clamp(Mathf.Min(prevOrtho, crashTargetOrthoSize + 0.15f), 2.4f, 3.8f);
                Vector3 snapPos = prevPos;
                if (targetProvider != null && targetProvider.HasValidTarget)
                {
                    Vector2 focus = targetProvider.TargetPosition;
                    snapPos = new Vector3(focus.x, focus.y + 0.18f, cameraConfig != null ? cameraConfig.CameraZ : prevPos.z);
                }

                transform.SetPositionAndRotation(snapPos, Quaternion.identity);
                managedCamera.orthographic = true;
                managedCamera.orthographicSize = snapOrtho;

                // Keep parallax sky/hills aligned to the exact snapshot camera framing before rendering.
                float snapAspect = (float)safeW / safeH;
                CameraUpdated?.Invoke(snapPos, snapOrtho, snapAspect, false);

                managedCamera.targetTexture = tempRt;
                managedCamera.Render();

                RenderTexture.active = tempRt;
                snapshot = new Texture2D(safeW, safeH, TextureFormat.RGBA32, mipChain: false);
                snapshot.wrapMode = TextureWrapMode.Clamp;
                snapshot.filterMode = FilterMode.Bilinear;
                snapshot.ReadPixels(new Rect(0, 0, safeW, safeH), 0, 0, recalculateMipMaps: false);
                snapshot.Apply(updateMipmaps: false, makeNoLongerReadable: false);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[HillRacing][Camera] Crash snapshot capture failed gracefully: {ex.Message}");
                if (snapshot != null)
                {
                    Destroy(snapshot);
                    snapshot = null;
                }
            }
            finally
            {
                managedCamera.targetTexture = prevCamTarget;
                RenderTexture.active = prevActiveRt;
                RenderTexture.ReleaseTemporary(tempRt);

                transform.SetPositionAndRotation(prevPos, prevRot);
                managedCamera.orthographicSize = prevOrtho;
                CameraUpdated?.Invoke(prevPos, prevOrtho, GetSafeAspect(), false);
            }

            return snapshot;
        }

        private void Awake()
        {
            if (managedCamera == null)
            {
                managedCamera = GetComponent<UnityEngine.Camera>();
            }

            if (targetProvider == null)
            {
                targetProvider = GetComponent<CameraTargetProvider>();
            }

            EnsureSubsystems();
            ApplyInitialCameraProperties();
        }

        private void LateUpdate()
        {
            StepCamera(Time.deltaTime);
        }

        public void StepCamera(float deltaTime)
        {
            if (cameraConfig == null || managedCamera == null)
            {
                return;
            }

            EnsureSubsystems();

            float dt = Mathf.Clamp(deltaTime, 0.0001f, 0.1f);
            float aspect = GetSafeAspect();

            if (targetProvider == null || !targetProvider.HasValidTarget)
            {
                transform.rotation = Quaternion.identity;
                CameraUpdated?.Invoke(transform.position, managedCamera.orthographicSize, aspect, false);
                return;
            }

            Vector2 targetPos = targetProvider.TargetPosition;
            Vector2 targetVel = targetProvider.TargetVelocity;

            if (!hasInitializedPosition)
            {
                SnapToTargetAndReset();
                return;
            }

            if (crashFocusActive)
            {
                float currentOrtho = managedCamera.orthographicSize;
                float zoomedOrtho = Mathf.SmoothDamp(
                    currentOrtho,
                    crashTargetOrthoSize,
                    ref crashZoomVelocity,
                    crashSmoothTime,
                    Mathf.Infinity,
                    dt);
                managedCamera.orthographic = true;
                managedCamera.orthographicSize = zoomedOrtho;

                Vector3 curPos = transform.position;
                float focusX = Mathf.SmoothDamp(curPos.x, targetPos.x, ref velocityX, crashSmoothTime * 0.9f, Mathf.Infinity, dt);
                float focusY = Mathf.SmoothDamp(curPos.y, targetPos.y + 0.18f, ref velocityY, crashSmoothTime * 0.9f, Mathf.Infinity, dt);
                Vector3 crashCamPos = new Vector3(focusX, focusY, cameraConfig.CameraZ);
                transform.SetPositionAndRotation(crashCamPos, Quaternion.identity);

                UpdateViewportTelemetry(targetPos, crashCamPos, zoomedOrtho, aspect);
                CameraUpdated?.Invoke(crashCamPos, zoomedOrtho, aspect, false);
                return;
            }

            // 1. Soft Dead-Zone Anchor Update (prevents small suspension vibrations from shaking camera).
            followAnchor.x = ApplySoftDeadZone(followAnchor.x, targetPos.x, cameraConfig.DeadZoneWidth * 0.5f, cameraConfig.MaxTrackingErrorX);
            followAnchor.y = ApplySoftDeadZone(followAnchor.y, targetPos.y, cameraConfig.DeadZoneHeight * 0.5f, cameraConfig.MaxTrackingErrorY);

            // 2. Terrain-Aware Inspection (never triggers chunk generation).
            ITerrainQueryService query = queryServiceOverride ?? (terrainGenerator != null ? terrainGenerator.QueryService : null);
            float dirSign = lookAhead.TravelDirection == CameraTravelDirection.Reverse ? -1f : 1f;
            TerrainFramingHint terrainHint = terrainAware.Evaluate(
                query,
                cameraConfig,
                targetPos,
                dirSign,
                zoomController.IsSustainedAirborne);

            // 3. Dynamic Zoom (Speed + Sustained Airborne + Terrain Variation).
            float newOrthoSize = zoomController.Step(
                cameraConfig,
                targetVel.magnitude,
                targetProvider.IsAirborne,
                terrainHint.HeightAboveGround,
                terrainHint.TerrainVariation01,
                dt);

            managedCamera.orthographic = true;
            managedCamera.orthographicSize = newOrthoSize;

            // 4. Horizontal Look-Ahead & Viewport Composition.
            float totalHorizontalOffset = lookAhead.Step(cameraConfig, targetVel.x, newOrthoSize, aspect, dt);

            // 5. Smooth Terrain Vertical Bias + Vertical Composition.
            currentTerrainBias = Mathf.SmoothDamp(
                currentTerrainBias,
                terrainHint.VerticalFramingBias,
                ref terrainBiasVelocity,
                Mathf.Max(0.1f, cameraConfig.VerticalDampingTime),
                Mathf.Infinity,
                dt);

            float verticalCompositionOffset = CameraLookAhead.ComputeVerticalCompositionOffset(cameraConfig.VehicleViewportY, newOrthoSize);

            float desiredX = followAnchor.x + totalHorizontalOffset;
            float desiredY = followAnchor.y + verticalCompositionOffset + currentTerrainBias;

            // 6. Smooth Follow Damping (Zero Camera Rotation).
            Vector3 currentPos = transform.position;
            float nextX = Mathf.SmoothDamp(currentPos.x, desiredX, ref velocityX, cameraConfig.HorizontalDampingTime, Mathf.Infinity, dt);
            float nextY = Mathf.SmoothDamp(currentPos.y, desiredY, ref velocityY, cameraConfig.VerticalDampingTime, Mathf.Infinity, dt);

            // Guarantee vehicle cannot escape the safe visible vertical bounds during extreme drops/climbs.
            float maxVerticalLag = newOrthoSize * 0.55f;
            nextY = Mathf.Clamp(nextY, targetPos.y - maxVerticalLag, targetPos.y + maxVerticalLag + verticalCompositionOffset);

            Vector3 finalPos = new Vector3(nextX, nextY, cameraConfig.CameraZ);
            transform.SetPositionAndRotation(finalPos, Quaternion.identity);

            UpdateViewportTelemetry(targetPos, finalPos, newOrthoSize, aspect);

            // 7. Lockstep Parallax & Background Update in the exact same LateUpdate frame.
            CameraUpdated?.Invoke(finalPos, newOrthoSize, aspect, false);
        }

        public static float ApplySoftDeadZone(float currentAnchor, float targetValue, float halfDeadZone, float maxError)
        {
            float effectiveHalf = Mathf.Min(Mathf.Max(0f, halfDeadZone), Mathf.Max(0.05f, maxError));
            float delta = targetValue - currentAnchor;
            if (Mathf.Abs(delta) <= effectiveHalf)
            {
                return currentAnchor;
            }

            return targetValue - (Mathf.Sign(delta) * effectiveHalf);
        }

        private void EnsureSubsystems()
        {
            if (lookAhead == null)
            {
                lookAhead = new CameraLookAhead(
                    cameraConfig != null ? cameraConfig.ForwardViewportX : 0.32f,
                    cameraConfig != null ? cameraConfig.BaseLookAhead * 0.5f : 0f);
            }

            if (zoomController == null)
            {
                zoomController = new CameraZoomController(cameraConfig != null ? cameraConfig.DefaultOrthographicSize : 5.5f);
            }

            if (terrainAware == null)
            {
                terrainAware = new TerrainAwareCamera();
            }
        }

        private void ApplyInitialCameraProperties()
        {
            if (managedCamera == null)
            {
                return;
            }

            managedCamera.orthographic = true;
            if (cameraConfig != null)
            {
                managedCamera.orthographicSize = cameraConfig.DefaultOrthographicSize;
            }

            transform.rotation = Quaternion.identity;
        }

        private float GetSafeAspect()
        {
            if (managedCamera != null && managedCamera.aspect > 0.1f)
            {
                return managedCamera.aspect;
            }

            return Screen.height > 0 ? Mathf.Max(1f, (float)Screen.width / Screen.height) : (16f / 9f);
        }

        private void UpdateViewportTelemetry(Vector2 targetPos, Vector3 camPos, float orthoSize, float aspect)
        {
            float viewHeight = Mathf.Max(0.1f, orthoSize * 2f);
            float viewWidth = Mathf.Max(0.1f, viewHeight * aspect);
            float vx = ((targetPos.x - camPos.x) / viewWidth) + 0.5f;
            float vy = ((targetPos.y - camPos.y) / viewHeight) + 0.5f;
            VehicleViewportPosition = new Vector2(vx, vy);
        }
    }
}
