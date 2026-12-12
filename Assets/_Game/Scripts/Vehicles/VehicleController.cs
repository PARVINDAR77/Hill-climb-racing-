using HillRacing.Configuration;
using HillRacing.Core;
using HillRacing.Input;
using HillRacing.Physics;
using HillRacing.Upgrades;
using UnityEngine;

namespace HillRacing.Vehicles
{
    public sealed class VehicleController : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private VehicleConfig vehicleConfig;

        [Header("Physics Subsystems")]
        [SerializeField] private Rigidbody2D chassisRigidbody;
        [SerializeField] private Collider2D chassisCollider;
        [SerializeField] private VehicleSuspension vehicleSuspension;
        [SerializeField] private WheelMotorController wheelMotorController;
        [SerializeField] private VehicleGroundState vehicleGroundState;
        [SerializeField] private AirRotationController airRotationController;

        [Header("Visuals & Camera")]
        [SerializeField] private VehicleVisualController visualController;
        [SerializeField] private Transform cameraTarget;

        private VehicleInputRouter inputRouter;
        private bool useOverrideInput;
        private VehicleInputState overrideInput;
        private VehicleInputState currentInput;
        private VehicleRuntimeStats activeRuntimeStats;
        private bool hasRuntimeStats;
        private bool controlsEnabled = true;
        private bool engineFuelAvailable = true;
        private bool isInitialized;

        public VehicleConfig Config => vehicleConfig;
        public VehicleRuntimeStats RuntimeStats => hasRuntimeStats ? activeRuntimeStats : VehicleRuntimeStats.FromBaseConfig(vehicleConfig);
        public bool ControlsEnabled => controlsEnabled;
        public bool HasFuel => engineFuelAvailable;
        public Rigidbody2D ChassisRigidbody => chassisRigidbody;
        public VehicleSuspension Suspension => vehicleSuspension;
        public WheelMotorController MotorController => wheelMotorController;
        public VehicleGroundState GroundState => vehicleGroundState;
        public AirRotationController AirController => airRotationController;
        public Transform CameraTarget => cameraTarget != null ? cameraTarget : (chassisRigidbody != null ? chassisRigidbody.transform : transform);
        public VehicleInputState CurrentInput => currentInput;

        public float ForwardSpeed => chassisRigidbody != null
            ? Vector2.Dot(chassisRigidbody.linearVelocity, chassisRigidbody.transform.right)
            : 0f;

        public float HorizontalSpeed => chassisRigidbody != null ? chassisRigidbody.linearVelocity.x : 0f;
        public float VerticalSpeed => chassisRigidbody != null ? chassisRigidbody.linearVelocity.y : 0f;
        public float ChassisAngleDegrees => chassisRigidbody != null ? NormalizeSignedAngle(chassisRigidbody.rotation) : 0f;
        public float ChassisAngularVelocity => chassisRigidbody != null ? chassisRigidbody.angularVelocity : 0f;
        public VehicleDriveMode CurrentDriveMode => wheelMotorController != null ? wheelMotorController.CurrentDriveMode : VehicleDriveMode.Coasting;
        public bool IsInitialized => isInitialized;

        public void ConfigureForTests(
            VehicleConfig config,
            Rigidbody2D chassisRb,
            Collider2D chassisCol,
            VehicleSuspension suspension,
            WheelMotorController motor,
            VehicleGroundState groundState,
            AirRotationController airController,
            VehicleVisualController visuals = null,
            Transform camTarget = null)
        {
            vehicleConfig = config;
            chassisRigidbody = chassisRb;
            chassisCollider = chassisCol;
            vehicleSuspension = suspension;
            wheelMotorController = motor;
            vehicleGroundState = groundState;
            airRotationController = airController;
            visualController = visuals;
            cameraTarget = camTarget;
        }

        public void Initialize(VehicleConfig configOverride, VehicleInputRouter router)
        {
            if (configOverride != null)
            {
                vehicleConfig = configOverride;
            }

            inputRouter = router;

            if (vehicleConfig == null)
            {
                GameLogger.Error("VehicleController is missing a VehicleConfig reference.");
                return;
            }

            if (!vehicleConfig.Validate(out string configError))
            {
                GameLogger.Error($"VehicleConfig validation failed: {configError}");
                return;
            }

            if (inputRouter != null)
            {
                inputRouter.SetConflictPriority(vehicleConfig.SimultaneousInputPriority);
            }

            ApplyChassisConfiguration();
            activeRuntimeStats = VehicleRuntimeStats.FromBaseConfig(vehicleConfig);
            hasRuntimeStats = true;
            controlsEnabled = true;
            engineFuelAvailable = true;
            vehicleSuspension?.ApplyConfig(vehicleConfig);
            vehicleGroundState?.ApplySensorSettings(
                vehicleConfig.GroundLayerMask,
                vehicleConfig.GroundedGracePeriod,
                vehicleConfig.MinGroundNormalY);
            airRotationController?.Configure(chassisRigidbody);
            wheelMotorController?.Configure(vehicleSuspension);
            wheelMotorController?.ResetMotorState();
            visualController?.Initialize(chassisRigidbody, vehicleSuspension);

            isInitialized = true;
        }

        public void SetControlsEnabled(bool enabled)
        {
            controlsEnabled = enabled;
            if (!enabled)
            {
                currentInput = VehicleInputState.Empty;
                wheelMotorController?.ResetMotorState();
            }
        }

        /// <summary>
        /// Cuts or restores forward engine power when fuel is exhausted without blocking
        /// natural momentum, coasting, downhill rolling, or braking.
        /// </summary>
        public void SetEngineFuelAvailable(bool available)
        {
            engineFuelAvailable = available;
            if (!available && wheelMotorController != null && currentInput.HasThrottle && !currentInput.HasBrake)
            {
                wheelMotorController.ResetMotorState();
            }
        }

        public void ApplyRuntimeStats(VehicleRuntimeStats stats)
        {
            activeRuntimeStats = stats;
            hasRuntimeStats = true;

            if (vehicleSuspension != null)
            {
                vehicleSuspension.ApplyUpgradeMultipliers(
                    stats.SuspensionFrequencyMultiplier,
                    stats.SuspensionDampingMultiplier);
                vehicleSuspension.ApplyTireFrictionMultiplier(stats.TireFrictionMultiplier);
            }
        }

        public void SetInputRouter(VehicleInputRouter router)
        {
            inputRouter = router;
            if (inputRouter != null && vehicleConfig != null)
            {
                inputRouter.SetConflictPriority(vehicleConfig.SimultaneousInputPriority);
            }
        }

        public void SetOverrideInput(VehicleInputState input)
        {
            useOverrideInput = true;
            overrideInput = VehicleInputResolver.ResolveConflicts(
                input,
                vehicleConfig != null ? vehicleConfig.SimultaneousInputPriority : SimultaneousInputPriority.BrakePriority);
        }

        public void ClearOverrideInput()
        {
            useOverrideInput = false;
            overrideInput = VehicleInputState.Empty;
        }

        public void ResetPhysicsState(Vector3 spawnPosition, Quaternion spawnRotation)
        {
            ClearOverrideInput();
            engineFuelAvailable = true;
            currentInput = VehicleInputState.Empty;
            wheelMotorController?.ResetMotorState();
            airRotationController?.ResetState();
            vehicleGroundState?.ResetState();

            if (chassisRigidbody != null)
            {
                chassisRigidbody.simulated = false;
                chassisRigidbody.linearVelocity = Vector2.zero;
                chassisRigidbody.angularVelocity = 0f;
                chassisRigidbody.transform.SetPositionAndRotation(spawnPosition, spawnRotation);
                chassisRigidbody.position = spawnPosition;
                chassisRigidbody.rotation = spawnRotation.eulerAngles.z;
            }

            if (vehicleSuspension != null && vehicleSuspension.WheelSlots != null)
            {
                WheelSuspensionSlot[] slots = vehicleSuspension.WheelSlots;
                for (int i = 0; i < slots.Length; i++)
                {
                    WheelSuspensionSlot slot = slots[i];
                    if (slot.wheelRigidbody == null)
                    {
                        continue;
                    }

                    Vector2 localAnchor = slot.wheelJoint != null ? slot.wheelJoint.anchor : slot.restLocalAnchor;
                    Vector3 worldWheelPos = chassisRigidbody != null
                        ? chassisRigidbody.transform.TransformPoint(localAnchor)
                        : spawnPosition + (Vector3)localAnchor;

                    slot.wheelRigidbody.simulated = false;
                    slot.wheelRigidbody.linearVelocity = Vector2.zero;
                    slot.wheelRigidbody.angularVelocity = 0f;
                    slot.wheelRigidbody.transform.SetPositionAndRotation(worldWheelPos, spawnRotation);
                    slot.wheelRigidbody.position = worldWheelPos;
                    slot.wheelRigidbody.rotation = spawnRotation.eulerAngles.z;
                }

                for (int i = 0; i < slots.Length; i++)
                {
                    if (slots[i].wheelRigidbody != null)
                    {
                        slots[i].wheelRigidbody.simulated = true;
                    }
                }
            }

            if (chassisRigidbody != null)
            {
                chassisRigidbody.simulated = true;
            }

            vehicleSuspension?.ApplyConfig(vehicleConfig);
        }

        private void Start()
        {
            if (!isInitialized && vehicleConfig != null)
            {
                Initialize(vehicleConfig, inputRouter);
            }
        }

        private void FixedUpdate()
        {
            if (!isInitialized || vehicleConfig == null || chassisRigidbody == null)
            {
                return;
            }

            float dt = Time.fixedDeltaTime;

            if (!controlsEnabled)
            {
                currentInput = VehicleInputState.Empty;
            }
            else
            {
                currentInput = useOverrideInput
                    ? overrideInput
                    : (inputRouter != null ? inputRouter.CurrentInput : VehicleInputState.Empty);
            }

            vehicleGroundState?.Evaluate(dt);

            VehicleInputState effectiveDriveInput = engineFuelAvailable
                ? currentInput
                : new VehicleInputState(0f, currentInput.Brake, currentInput.ResetRequested);

            float forwardSpeed = ForwardSpeed;
            VehicleRuntimeStats effectiveStats = RuntimeStats;
            wheelMotorController?.StepMotor(vehicleConfig, effectiveStats, effectiveDriveInput, forwardSpeed, dt);

            int groundedWheels = vehicleGroundState != null ? vehicleGroundState.GroundedWheelCount : 0;
            if (engineFuelAvailable)
            {
                ApplyGroundedTractionDriveAssist(effectiveStats, forwardSpeed, groundedWheels);
            }

            airRotationController?.StepAirControl(vehicleConfig, effectiveDriveInput, groundedWheels, dt, effectiveStats.AirRotationTorque);
        }

        private void ApplyGroundedTractionDriveAssist(VehicleRuntimeStats stats, float forwardSpeed, int groundedWheels)
        {
            if (groundedWheels <= 0 || !currentInput.HasThrottle || currentInput.HasBrake || chassisRigidbody == null)
            {
                return;
            }

            // Smoothly taper traction drive assist when pitched steep so wheelies never turn into vertical rocket lifts.
            float upY = chassisRigidbody.transform.up.y;
            float uprightFactor = Mathf.Clamp01((upY - 0.55f) / 0.30f);
            if (uprightFactor <= 0.001f)
            {
                return;
            }

            float maxSpeed = stats.MaxForwardSpeed > 0.5f ? stats.MaxForwardSpeed : vehicleConfig.MaxForwardSpeed;
            if (forwardSpeed >= maxSpeed)
            {
                return;
            }

            float speedRatio = Mathf.Clamp01(Mathf.Max(0f, forwardSpeed) / maxSpeed);
            float headroomFactor = Mathf.Pow(1f - speedRatio, 0.52f);
            float baseTorque = Mathf.Max(1f, vehicleConfig.MaxMotorTorque);
            float torqueRatio = Mathf.Clamp(stats.MaxMotorTorque / baseTorque, 0.5f, 3.5f);
            float awdBonus = stats.EffectiveDrivetrainMode == VehicleDrivetrainMode.AllWheelDrive ? 1.15f : 1.0f;
            float contactScale = groundedWheels >= 2 ? 1.0f : 0.42f;
            float gripScale = Mathf.Sqrt(Mathf.Clamp(stats.TireFrictionMultiplier, 0.7f, 2.2f));
            float curveMult = vehicleConfig.EvaluateTorqueMultiplier(speedRatio);
            float gravityScale = Mathf.Clamp(Mathf.Abs(Physics2D.gravity.y) / 9.81f, 0.48f, 1.05f);

            // Compute total vehicle mass so acceleration scales cleanly across light bikes and heavy trucks.
            // Stock Lv1 vehicles must carry momentum on steep climbs while Engine/Tire upgrades deliver big climbing gains.
            float totalMass = chassisRigidbody.mass + vehicleConfig.FrontWheelMass + vehicleConfig.RearWheelMass;
            float targetAccel = Mathf.Clamp(
                maxSpeed * 0.185f * Mathf.Lerp(1f, torqueRatio, 0.78f) * awdBonus * gripScale * curveMult * gravityScale,
                1.0f,
                9.8f);

            float driveForce = totalMass * targetAccel * currentInput.Throttle * headroomFactor * contactScale * uprightFactor;
            Vector2 driveDir = chassisRigidbody.transform.right;
            // Clamp upward drive component so steep wheelies push forward along hills rather than launching straight up.
            if (driveDir.y > 0.48f)
            {
                driveDir.y = 0.48f;
                driveDir.Normalize();
            }

            chassisRigidbody.AddForce(driveDir * driveForce, ForceMode2D.Force);
        }

        private void ApplyChassisConfiguration()
        {
            if (chassisRigidbody == null || vehicleConfig == null)
            {
                return;
            }

            chassisRigidbody.bodyType = RigidbodyType2D.Dynamic;
            chassisRigidbody.simulated = true;
            chassisRigidbody.mass = vehicleConfig.ChassisMass;
            chassisRigidbody.gravityScale = vehicleConfig.GravityScale;
            chassisRigidbody.linearDamping = vehicleConfig.ChassisLinearDamping;
            chassisRigidbody.angularDamping = vehicleConfig.ChassisAngularDamping;
            chassisRigidbody.centerOfMass = vehicleConfig.CenterOfMassOffset;
            chassisRigidbody.interpolation = RigidbodyInterpolation2D.Interpolate;
            chassisRigidbody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            chassisRigidbody.constraints = RigidbodyConstraints2D.None;

            if (chassisCollider != null && vehicleConfig.ChassisMaterial != null)
            {
                chassisCollider.sharedMaterial = vehicleConfig.ChassisMaterial;
            }
        }

        private static float NormalizeSignedAngle(float angleDeg)
        {
            float wrapped = angleDeg % 360f;
            if (wrapped > 180f)
            {
                wrapped -= 360f;
            }
            else if (wrapped < -180f)
            {
                wrapped += 360f;
            }

            return wrapped;
        }

        private void OnDrawGizmosSelected()
        {
            if (chassisRigidbody != null)
            {
                Vector3 comWorld = chassisRigidbody.transform.TransformPoint(
                    vehicleConfig != null ? vehicleConfig.CenterOfMassOffset : chassisRigidbody.centerOfMass);
                Gizmos.color = Color.yellow;
                Gizmos.DrawSphere(comWorld, 0.08f);
            }

            if (vehicleSuspension != null && vehicleSuspension.WheelSlots != null)
            {
                WheelSuspensionSlot[] slots = vehicleSuspension.WheelSlots;
                for (int i = 0; i < slots.Length; i++)
                {
                    if (slots[i].wheelRigidbody != null)
                    {
                        Gizmos.color = Color.magenta;
                        float r = slots[i].wheelCollider != null ? slots[i].wheelCollider.radius : 0.38f;
                        Gizmos.DrawWireSphere(slots[i].wheelRigidbody.transform.position, r);
                    }

                    if (slots[i].wheelJoint != null && chassisRigidbody != null)
                    {
                        Vector3 anchorWorld = chassisRigidbody.transform.TransformPoint(slots[i].wheelJoint.anchor);
                        Gizmos.color = Color.white;
                        Gizmos.DrawWireCube(anchorWorld, Vector3.one * 0.1f);
                    }
                }
            }
        }
    }
}
