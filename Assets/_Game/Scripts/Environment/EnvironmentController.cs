using HillRacing.Camera;
using HillRacing.Configuration;
using HillRacing.Core;
using HillRacing.Environment.Clouds;
using HillRacing.Environment.Decorations;
using HillRacing.Environment.Parallax;
using HillRacing.Environment.Vegetation;
using HillRacing.Terrain.Streaming;
using UnityEngine;

namespace HillRacing.Environment
{
    /// <summary>
    /// Master countryside environment coordinator.
    /// Binds to GameplayCameraController.CameraUpdated so sky, clouds, repeating hills/mountains,
    /// background vegetation, and world-space terrain decorations update in strict lockstep
    /// after the camera's final LateUpdate transform is calculated.
    /// </summary>
    public sealed class EnvironmentController : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private EnvironmentConfig environmentConfig;

        [Header("Subsystems")]
        [SerializeField] private ParallaxController parallaxController;
        [SerializeField] private CloudController cloudController;
        [SerializeField] private VegetationController vegetationController;
        [SerializeField] private TerrainDecorationSpawner terrainDecorationSpawner;

        private GameplayCameraController boundCamera;
        private TerrainGenerator boundTerrainGenerator;
        private bool isInitialized;

        public EnvironmentConfig Config => environmentConfig;
        public bool IsInitialized => isInitialized;
        public int ActiveBackgroundTileCount => parallaxController != null ? parallaxController.TotalActiveBackgroundTiles : 0;
        public int ActiveCloudCount => cloudController != null ? cloudController.ActiveCloudCount : 0;
        public int ActiveBackgroundVegetationCount => vegetationController != null ? vegetationController.ActiveVegetationCount : 0;
        public int ActiveTerrainDecorationCount => terrainDecorationSpawner != null ? terrainDecorationSpawner.ActiveDecorationCount : 0;

        public void ConfigureForTests(
            EnvironmentConfig config,
            ParallaxController parallax,
            CloudController clouds,
            VegetationController vegetation,
            TerrainDecorationSpawner decorations)
        {
            environmentConfig = config;
            parallaxController = parallax;
            cloudController = clouds;
            vegetationController = vegetation;
            terrainDecorationSpawner = decorations;
        }

        public bool Initialize(GameplayCameraController cameraController, TerrainGenerator terrainGenerator)
        {
            if (environmentConfig == null)
            {
                GameLogger.Error("EnvironmentController cannot initialize because EnvironmentConfig is unassigned.");
                return false;
            }

            if (!environmentConfig.Validate(out string error))
            {
                GameLogger.Error($"EnvironmentController aborted due to invalid EnvironmentConfig: {error}");
                return false;
            }

            UnbindCamera();
            boundCamera = cameraController;
            boundTerrainGenerator = terrainGenerator;

            Vector3 camPos = boundCamera != null ? boundCamera.transform.position : new Vector3(0f, 0f, -10f);
            float orthoSize = boundCamera != null ? boundCamera.CurrentOrthographicSize : 5.5f;
            float aspect = boundCamera != null && boundCamera.ManagedCamera != null && boundCamera.ManagedCamera.aspect > 0.1f
                ? boundCamera.ManagedCamera.aspect
                : (16f / 9f);

            if (boundCamera != null && boundCamera.ManagedCamera != null)
            {
                boundCamera.ManagedCamera.backgroundColor = environmentConfig.CameraFallbackSkyColor;
            }

            parallaxController?.Initialize(environmentConfig, camPos, orthoSize, aspect);
            cloudController?.Initialize(environmentConfig, camPos, orthoSize, aspect);
            vegetationController?.Initialize(environmentConfig, camPos, orthoSize, aspect);
            terrainDecorationSpawner?.Initialize(environmentConfig, boundTerrainGenerator);
            terrainDecorationSpawner?.SyncWithActiveTerrain(0f);

            if (boundCamera != null)
            {
                boundCamera.CameraUpdated += HandleCameraUpdated;
            }

            isInitialized = true;
            return true;
        }

        public void ResetEnvironment(Vector3 cameraWorldPos, float orthographicSize, float aspectRatio)
        {
            if (!isInitialized)
            {
                return;
            }

            terrainDecorationSpawner?.ClearAllDecorations();
            parallaxController?.UpdateParallax(cameraWorldPos, orthographicSize, aspectRatio, isReset: true);
            cloudController?.UpdateClouds(cameraWorldPos, orthographicSize, aspectRatio, 0f, isReset: true);
            vegetationController?.UpdateVegetation(cameraWorldPos, orthographicSize, aspectRatio, 0f, isReset: true);
            terrainDecorationSpawner?.SyncWithActiveTerrain(0f);
        }

        private void OnDisable()
        {
            UnbindCamera();
        }

        private void OnDestroy()
        {
            UnbindCamera();
        }

        private void UnbindCamera()
        {
            if (boundCamera != null)
            {
                boundCamera.CameraUpdated -= HandleCameraUpdated;
            }
        }

        private void HandleCameraUpdated(Vector3 cameraWorldPos, float orthographicSize, float aspectRatio, bool isTeleportReset)
        {
            if (!isInitialized)
            {
                return;
            }

            if (isTeleportReset)
            {
                ResetEnvironment(cameraWorldPos, orthographicSize, aspectRatio);
                return;
            }

            float dt = Time.deltaTime;
            parallaxController?.UpdateParallax(cameraWorldPos, orthographicSize, aspectRatio, isReset: false);
            cloudController?.UpdateClouds(cameraWorldPos, orthographicSize, aspectRatio, dt, isReset: false);
            vegetationController?.UpdateVegetation(cameraWorldPos, orthographicSize, aspectRatio, dt, isReset: false);
            terrainDecorationSpawner?.SyncWithActiveTerrain(dt);
        }
    }
}
