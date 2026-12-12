using System;
using HillRacing.Camera;
using HillRacing.Configuration;
using HillRacing.Core;
using HillRacing.Input;
using HillRacing.UI.Controls;
using UnityEngine;

namespace HillRacing.Vehicles
{
    public sealed class VehicleSpawner : MonoBehaviour
    {
        [Header("Vehicle Setup")]
        [SerializeField] private VehicleConfig vehicleConfig;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private bool spawnOnStart = true;

        [Header("Scene Integrations (Optional)")]
        [SerializeField] private VehicleInputRouter inputRouter;
        [SerializeField] private DevelopmentFollowCamera followCamera;
        [SerializeField] private VehicleDebugOverlay debugOverlay;

        private VehicleController activeVehicle;

        public VehicleController ActiveVehicle => activeVehicle;
        public VehicleConfig ConfiguredVehicle => vehicleConfig;
        public Vector3 SpawnPosition => spawnPoint != null ? spawnPoint.position : transform.position;
        public Quaternion SpawnRotation => spawnPoint != null ? spawnPoint.rotation : Quaternion.identity;

        public event Action<VehicleController> VehicleSpawned;

        public void SetVehicleConfig(VehicleConfig config)
        {
            if (config != null)
            {
                vehicleConfig = config;
            }
        }

        public void Configure(
            VehicleConfig config,
            Transform spawn,
            VehicleInputRouter router = null,
            DevelopmentFollowCamera cameraFollow = null,
            VehicleDebugOverlay overlay = null)
        {
            vehicleConfig = config;
            spawnPoint = spawn;
            inputRouter = router;
            followCamera = cameraFollow;
            debugOverlay = overlay;
        }

        private void Start()
        {
            if (spawnOnStart)
            {
                SpawnVehicle();
            }
        }

        public VehicleController SpawnVehicle()
        {
            if (activeVehicle != null)
            {
                GameLogger.Warning("VehicleSpawner already has an active vehicle instance. Use RespawnActiveVehicle() to recreate.");
                return activeVehicle;
            }

            if (vehicleConfig == null)
            {
                GameLogger.Error("VehicleSpawner cannot spawn because VehicleConfig is null.");
                return null;
            }

            if (!vehicleConfig.Validate(out string error))
            {
                GameLogger.Error($"VehicleSpawner aborted due to invalid VehicleConfig: {error}");
                return null;
            }

            if (vehicleConfig.VehiclePrefab == null)
            {
                GameLogger.Error($"VehicleConfig '{vehicleConfig.DisplayName}' has no VehiclePrefab assigned.");
                return null;
            }

            GameObject instance = Instantiate(vehicleConfig.VehiclePrefab, SpawnPosition, SpawnRotation);
            instance.name = vehicleConfig.VehiclePrefab.name;
            if (!instance.activeSelf)
            {
                instance.SetActive(true);
            }

            VehicleController controller = instance.GetComponent<VehicleController>();
            if (controller == null)
            {
                GameLogger.Error("Spawned vehicle prefab is missing a VehicleController component.");
                Destroy(instance);
                return null;
            }

            activeVehicle = controller;
            activeVehicle.Initialize(vehicleConfig, inputRouter);

            followCamera?.SetTarget(activeVehicle.CameraTarget, snapImmediately: true);
            debugOverlay?.SetVehicle(activeVehicle);

            VehicleSpawned?.Invoke(activeVehicle);
            return activeVehicle;
        }

        public VehicleController RespawnActiveVehicle()
        {
            inputRouter?.ClearAllInputs();

            if (activeVehicle != null)
            {
                Destroy(activeVehicle.gameObject);
                activeVehicle = null;
            }

            return SpawnVehicle();
        }

        private void OnDrawGizmos()
        {
            Vector3 pos = SpawnPosition;
            Gizmos.color = new Color(0.2f, 0.9f, 0.35f, 0.9f);
            Gizmos.DrawWireCube(pos, new Vector3(2.8f, 1.3f, 0.1f));
            Gizmos.DrawLine(pos, pos + Vector3.right * 1.6f);
        }
    }
}
