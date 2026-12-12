using System;
using HillRacing.Physics;
using HillRacing.Vehicles;
using UnityEngine;

namespace HillRacing.Camera
{
    /// <summary>
    /// Supplies the active vehicle's stable camera anchor, velocity body, and ground-contact state.
    /// Safely handles vehicle respawns, future vehicle switching, and destroyed target references.
    /// </summary>
    public sealed class CameraTargetProvider : MonoBehaviour
    {
        [SerializeField] private VehicleController activeVehicle;
        [SerializeField] private Transform fallbackTarget;

        public VehicleController ActiveVehicle => activeVehicle;

        public Transform TargetTransform
        {
            get
            {
                if (activeVehicle != null)
                {
                    return activeVehicle.CameraTarget;
                }

                return fallbackTarget;
            }
        }

        public Rigidbody2D TargetRigidbody => activeVehicle != null ? activeVehicle.ChassisRigidbody : null;
        public VehicleGroundState GroundState => activeVehicle != null ? activeVehicle.GroundState : null;
        public bool HasValidTarget => TargetTransform != null;

        public Vector2 TargetPosition
        {
            get
            {
                Transform target = TargetTransform;
                return target != null ? (Vector2)target.position : Vector2.zero;
            }
        }

        public Vector2 TargetVelocity
        {
            get
            {
                Rigidbody2D body = TargetRigidbody;
                return body != null ? body.linearVelocity : Vector2.zero;
            }
        }

        public bool IsAirborne => GroundState != null && GroundState.IsAirborne;

        public event Action<VehicleController> TargetChanged;

        public void SetVehicle(VehicleController vehicle)
        {
            activeVehicle = vehicle;
            fallbackTarget = vehicle != null ? vehicle.CameraTarget : null;
            TargetChanged?.Invoke(activeVehicle);
        }

        public void SetTransformTarget(Transform target)
        {
            activeVehicle = target != null ? target.GetComponentInParent<VehicleController>() : null;
            fallbackTarget = target;
            TargetChanged?.Invoke(activeVehicle);
        }

        public void ClearTarget()
        {
            activeVehicle = null;
            fallbackTarget = null;
            TargetChanged?.Invoke(null);
        }
    }
}
