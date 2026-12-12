using System;
using HillRacing.Camera;
using HillRacing.Core;
using HillRacing.Input;
using UnityEngine;

namespace HillRacing.Vehicles
{
    public sealed class VehicleResetController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private VehicleSpawner vehicleSpawner;
        [SerializeField] private VehicleInputRouter inputRouter;
        [SerializeField] private DevelopmentFollowCamera followCamera;

        [Header("Reset Behaviour")]
        [Tooltip("When true, cleanly destroys and recreates the vehicle prefab for guaranteed zero-impulse alignment.")]
        [SerializeField] private bool recreatePrefabOnReset = true;
        [SerializeField] private float fallOutOfBoundsY = -20f;
        [SerializeField] private bool autoResetOnFallOutOfBounds = true;

        private Func<bool> customResetHandler;

        public int ResetCount { get; private set; }

        public void SetCustomResetHandler(Func<bool> handler)
        {
            customResetHandler = handler;
        }

        public void ClearCustomResetHandler()
        {
            customResetHandler = null;
        }

        public void Configure(
            VehicleSpawner spawner,
            VehicleInputRouter router,
            DevelopmentFollowCamera cam = null,
            bool recreateOnReset = true)
        {
            vehicleSpawner = spawner;
            inputRouter = router;
            followCamera = cam;
            recreatePrefabOnReset = recreateOnReset;
        }

        private void Update()
        {
            if (inputRouter != null && inputRouter.ConsumeResetRequest())
            {
                ResetVehicle();
                return;
            }

            if (autoResetOnFallOutOfBounds &&
                vehicleSpawner != null &&
                vehicleSpawner.ActiveVehicle != null &&
                vehicleSpawner.ActiveVehicle.ChassisRigidbody != null &&
                vehicleSpawner.ActiveVehicle.ChassisRigidbody.position.y < fallOutOfBoundsY)
            {
                GameLogger.Info("Vehicle fell below test track bounds; resetting to spawn.");
                ResetVehicle();
            }
        }

        public void ResetVehicle()
        {
            if (vehicleSpawner == null)
            {
                GameLogger.Warning("VehicleResetController cannot reset because VehicleSpawner is not assigned.");
                return;
            }

            inputRouter?.ClearAllInputs();

            if (customResetHandler != null && customResetHandler.Invoke())
            {
                ResetCount++;
                return;
            }

            if (recreatePrefabOnReset || vehicleSpawner.ActiveVehicle == null)
            {
                VehicleController respawned = vehicleSpawner.RespawnActiveVehicle();
                if (respawned != null)
                {
                    followCamera?.SetTarget(respawned.CameraTarget, snapImmediately: true);
                }
            }
            else
            {
                VehicleController active = vehicleSpawner.ActiveVehicle;
                active.ResetPhysicsState(vehicleSpawner.SpawnPosition, vehicleSpawner.SpawnRotation);
                followCamera?.SetTarget(active.CameraTarget, snapImmediately: true);
            }

            ResetCount++;
        }
    }
}
