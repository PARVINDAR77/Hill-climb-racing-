using HillRacing.Camera;
using HillRacing.Configuration;
using HillRacing.Core;
using HillRacing.Environment;
using HillRacing.Input;
using HillRacing.UI.Controls;
using HillRacing.Upgrades;
using HillRacing.Vehicles;
using UnityEngine;

namespace HillRacing.Terrain.Streaming
{
    /// <summary>
    /// Authoritative gameplay scene coordinator for Phase 4 endless terrain + vehicle startup.
    /// Enforces deterministic initialization order:
    /// 1) Generate initial safe starting terrain synchronously
    /// 2) Compute ground-accurate spawn height from TerrainQueryService and VehicleConfig dimensions
    /// 3) Spawn Vehicle_Jeep via VehicleSpawner & bind streaming, camera, input, reset, and debug overlays.
    /// </summary>
    public sealed class GameplayTerrainBootstrap : MonoBehaviour
    {
        [Header("Terrain & Vehicle Systems")]
        [SerializeField] private TerrainGenerator terrainGenerator;
        [SerializeField] private TerrainStreamingController streamingController;
        [SerializeField] private VehicleSpawner vehicleSpawner;
        [SerializeField] private VehicleResetController resetController;
        [SerializeField] private VehicleInputRouter inputRouter;
        [SerializeField] private Transform vehicleSpawnPoint;

        [Header("Scene Integrations")]
        [SerializeField] private DevelopmentFollowCamera followCamera;
        [SerializeField] private GameplayCameraController gameplayCamera;
        [SerializeField] private EnvironmentController environmentController;
        [SerializeField] private TerrainDebugOverlay terrainDebugOverlay;
        [SerializeField] private CameraEnvironmentDebugOverlay cameraEnvDebugOverlay;

        [Header("Spawn & Run Settings")]
        [SerializeField] private bool initializeOnStart = true;
        [SerializeField] [Range(0.05f, 1.0f)] private float spawnWheelClearance = 0.18f;
        [SerializeField] private float spawnWorldX = 0f;

        private bool isBootstrapped;
        private VehicleRuntimeStats pendingRuntimeStats;
        private bool hasPendingRuntimeStats;
        private GameObject spawnedStageEnvironmentInstance;

        public bool IsBootstrapped => isBootstrapped;
        public TerrainGenerator TerrainGenerator => terrainGenerator;
        public TerrainStreamingController StreamingController => streamingController;
        public GameplayCameraController GameplayCamera => gameplayCamera;
        public VehicleController ActiveVehicle => vehicleSpawner != null ? vehicleSpawner.ActiveVehicle : null;

        public void ConfigureForTests(
            TerrainGenerator generator,
            TerrainStreamingController streaming,
            VehicleSpawner spawner,
            VehicleResetController resetCtrl = null,
            VehicleInputRouter router = null,
            Transform spawnPoint = null,
            DevelopmentFollowCamera cam = null,
            TerrainDebugOverlay debugOverlay = null,
            bool autoStart = false)
        {
            terrainGenerator = generator;
            streamingController = streaming;
            vehicleSpawner = spawner;
            resetController = resetCtrl;
            inputRouter = router;
            vehicleSpawnPoint = spawnPoint;
            followCamera = cam;
            terrainDebugOverlay = debugOverlay;
            initializeOnStart = autoStart;
        }

        public void ApplySelectedContent(StageConfig stage, VehicleConfig vehicle, VehicleRuntimeStats runtimeStats)
        {
            pendingRuntimeStats = runtimeStats;
            hasPendingRuntimeStats = true;

            if (vehicle != null && vehicleSpawner != null)
            {
                vehicleSpawner.SetVehicleConfig(vehicle);
            }

            if (stage == null)
            {
                return;
            }

            if (stage.TerrainConfig != null && terrainGenerator != null)
            {
                terrainGenerator.SetTerrainConfig(stage.TerrainConfig);
            }

            if (stage.EnvironmentPrefab != null)
            {
                string targetName = stage.EnvironmentPrefab.name;
                bool needsSwap = environmentController == null ||
                    !string.Equals(environmentController.gameObject.name.Replace("(Clone)", string.Empty).Trim(), targetName, System.StringComparison.OrdinalIgnoreCase);

                if (needsSwap)
                {
                    if (spawnedStageEnvironmentInstance != null)
                    {
                        Destroy(spawnedStageEnvironmentInstance);
                        spawnedStageEnvironmentInstance = null;
                    }
                    else if (environmentController != null)
                    {
                        environmentController.gameObject.SetActive(false);
                    }

                    spawnedStageEnvironmentInstance = Instantiate(stage.EnvironmentPrefab);
                    spawnedStageEnvironmentInstance.name = targetName;
                    spawnedStageEnvironmentInstance.SetActive(true);
                    environmentController = spawnedStageEnvironmentInstance.GetComponent<EnvironmentController>();
                }
            }
        }

        private void Start()
        {
            if (initializeOnStart)
            {
                BootstrapRun(seedOverride: null);
            }
        }

        private void OnDisable()
        {
            if (resetController != null)
            {
                resetController.ClearCustomResetHandler();
            }
        }

        public bool BootstrapRun(int? seedOverride = null)
        {
            if (terrainGenerator == null || vehicleSpawner == null)
            {
                GameLogger.Error("GameplayTerrainBootstrap requires TerrainGenerator and VehicleSpawner references.");
                return false;
            }

            if (AppServices.IsInitialized && AppServices.GameState != null)
            {
                AppServices.GameState.SetState(GameState.Gameplay);
            }

            inputRouter?.ClearAllInputs();

            // 1. Initialize & synchronously build starting terrain before vehicle creation.
            if (!terrainGenerator.Initialize(seedOverride))
            {
                return false;
            }

            if (!terrainGenerator.EnsureInitialTerrainReady(spawnWorldX))
            {
                return false;
            }

            // 2. Compute exact wheel-clearance spawn position using TerrainQueryService.
            UpdateSafeSpawnTransform();

            // 3. Spawn vehicle cleanly (avoiding duplicates if already active).
            VehicleController vehicle = vehicleSpawner.ActiveVehicle != null
                ? vehicleSpawner.RespawnActiveVehicle()
                : vehicleSpawner.SpawnVehicle();

            if (vehicle == null)
            {
                GameLogger.Error("GameplayTerrainBootstrap failed to spawn VehicleController.");
                return false;
            }

            if (hasPendingRuntimeStats)
            {
                vehicle.ApplyRuntimeStats(pendingRuntimeStats);
            }

            BindActiveVehicle(vehicle);

            if (environmentController != null && !environmentController.IsInitialized)
            {
                environmentController.Initialize(gameplayCamera, terrainGenerator);
            }

            cameraEnvDebugOverlay?.SetTargets(gameplayCamera, environmentController);

            if (resetController != null)
            {
                resetController.SetCustomResetHandler(HandleResetRequested);
            }

            isBootstrapped = true;
            return true;
        }

        /// <summary>
        /// Resets both terrain streaming and the vehicle cleanly.
        /// Pass null for newSeed to preserve the current world seed; pass an explicit seed to test variation.
        /// </summary>
        public bool ResetRun(int? newSeed = null)
        {
            if (terrainGenerator == null || vehicleSpawner == null)
            {
                return false;
            }

            inputRouter?.ClearAllInputs();

            if (!terrainGenerator.ResetTerrain(newSeed, spawnWorldX))
            {
                return false;
            }

            UpdateSafeSpawnTransform();

            VehicleController respawned = vehicleSpawner.RespawnActiveVehicle();
            if (respawned == null)
            {
                return false;
            }

            if (hasPendingRuntimeStats)
            {
                respawned.ApplyRuntimeStats(pendingRuntimeStats);
            }

            BindActiveVehicle(respawned);
            return true;
        }

        public Vector3 ComputeSafeSpawnPosition(VehicleConfig vehicleConfig, float worldX)
        {
            float baseGroundY = 0f;
            float wheelReachBelowChassis = 0.90f;

            if (vehicleConfig != null)
            {
                float frontBottom = Mathf.Abs(vehicleConfig.FrontWheelAnchorOffset.y) + vehicleConfig.FrontWheelRadius;
                float rearBottom = Mathf.Abs(vehicleConfig.RearWheelAnchorOffset.y) + vehicleConfig.RearWheelRadius;
                wheelReachBelowChassis = Mathf.Max(frontBottom, rearBottom);

                float frontX = worldX + vehicleConfig.FrontWheelAnchorOffset.x;
                float rearX = worldX + vehicleConfig.RearWheelAnchorOffset.x;

                if (terrainGenerator != null && terrainGenerator.QueryService != null)
                {
                    terrainGenerator.QueryService.TryGetHeightAtX(worldX, out float centerY);
                    terrainGenerator.QueryService.TryGetHeightAtX(frontX, out float frontY);
                    terrainGenerator.QueryService.TryGetHeightAtX(rearX, out float rearY);
                    baseGroundY = Mathf.Max(centerY, Mathf.Max(frontY, rearY));
                }
            }
            else if (terrainGenerator != null && terrainGenerator.QueryService != null)
            {
                terrainGenerator.QueryService.TryGetHeightAtX(worldX, out baseGroundY);
            }

            float unityX = terrainGenerator != null ? (float)(worldX - terrainGenerator.WorldOriginOffsetX) : worldX;
            return new Vector3(unityX, baseGroundY + wheelReachBelowChassis + spawnWheelClearance, 0f);
        }

        private void UpdateSafeSpawnTransform()
        {
            if (vehicleSpawnPoint == null)
            {
                return;
            }

            Vector3 safePos = ComputeSafeSpawnPosition(vehicleSpawner.ConfiguredVehicle, spawnWorldX);
            vehicleSpawnPoint.SetPositionAndRotation(safePos, Quaternion.identity);
        }

        private void BindActiveVehicle(VehicleController vehicle)
        {
            Transform trackingTarget = vehicle.ChassisRigidbody != null
                ? vehicle.ChassisRigidbody.transform
                : vehicle.transform;

            if (streamingController != null)
            {
                streamingController.SetTrackedVehicle(trackingTarget, vehicle.ChassisRigidbody);
            }

            if (gameplayCamera != null)
            {
                gameplayCamera.SetTerrainQueryService(terrainGenerator != null ? terrainGenerator.QueryService : null);
                gameplayCamera.SetVehicleTarget(vehicle, snapImmediately: true);
            }
            else
            {
                followCamera?.SetTarget(vehicle.CameraTarget, snapImmediately: true);
            }

            terrainDebugOverlay?.SetTargets(terrainGenerator, streamingController, trackingTarget);
            cameraEnvDebugOverlay?.SetTargets(gameplayCamera, environmentController);
        }

        private bool HandleResetRequested()
        {
            return ResetRun(newSeed: null);
        }
    }
}
