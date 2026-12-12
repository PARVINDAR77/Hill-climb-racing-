using System;
using UnityEngine;

namespace HillRacing.Configuration
{
    public enum VehicleDrivetrainMode
    {
        RearWheelDrive = 0,
        FrontWheelDrive = 1,
        AllWheelDrive = 2
    }

    public enum SimultaneousInputPriority
    {
        BrakePriority = 0,
        GasPriority = 1,
        CancelBoth = 2
    }

    [CreateAssetMenu(fileName = "Vehicle_Config", menuName = "Hill Racing/Vehicles/Vehicle Config")]
    public sealed class VehicleConfig : ScriptableObject
    {
        [Header("Identification")]
        [SerializeField] private string vehicleId = "jeep_default";
        [SerializeField] private string displayName = "Hill Jeep";
        [SerializeField] [TextArea(2, 3)] private string description = "Balanced classic 4x4 climber built for every hill.";
        [SerializeField] private GameObject vehiclePrefab;
        [SerializeField] private Sprite previewSprite;
        [SerializeField] [Min(0)] private int unlockCost = 0;

        [Header("Fuel & Audio Profile")]
        [SerializeField] [Min(10f)] private float fuelCapacity = 100f;
        [SerializeField] [Min(0.1f)] private float baseFuelDrainPerSecond = 2.4f;
        [SerializeField] [Min(0f)] private float throttleFuelDrainPerSecond = 2.6f;
        [SerializeField] [Range(0.4f, 2.0f)] private float enginePitchBase = 0.85f;
        [SerializeField] [Range(0.8f, 3.0f)] private float enginePitchMax = 1.95f;
        [SerializeField] private bool isElectricEngine;
        [SerializeField] private Vector2 exhaustLocalOffset = new Vector2(-1.45f, -0.08f);

        [Header("Chassis Physics")]
        [SerializeField] [Min(0.1f)] private float chassisMass = 2.0f;
        [SerializeField] [Min(0f)] private float gravityScale = 1.0f;
        [SerializeField] private Vector2 centerOfMassOffset = new Vector2(0f, -0.15f);
        [SerializeField] [Min(0f)] private float chassisLinearDamping = 0.05f;
        [SerializeField] [Min(0f)] private float chassisAngularDamping = 0.15f;
        [SerializeField] private PhysicsMaterial2D chassisMaterial;

        [Header("Wheel Physics")]
        [SerializeField] [Min(0.05f)] private float frontWheelMass = 0.5f;
        [SerializeField] [Min(0.05f)] private float rearWheelMass = 0.5f;
        [SerializeField] [Min(0.05f)] private float frontWheelRadius = 0.38f;
        [SerializeField] [Min(0.05f)] private float rearWheelRadius = 0.38f;
        [SerializeField] [Min(0f)] private float wheelLinearDamping = 0.02f;
        [SerializeField] [Min(0f)] private float wheelAngularDamping = 0.05f;
        [SerializeField] private PhysicsMaterial2D tireMaterial;

        [Header("Engine & Drivetrain")]
        [SerializeField] private VehicleDrivetrainMode drivetrainMode = VehicleDrivetrainMode.RearWheelDrive;
        [SerializeField] [Min(10f)] private float maxMotorSpeed = 1000f;
        [SerializeField] [Min(1f)] private float maxMotorTorque = 150f;
        [SerializeField] [Min(0.5f)] private float accelerationResponse = 6.0f;
        [SerializeField] [Min(1f)] private float reverseTorque = 110f;
        [SerializeField] [Min(1f)] private float brakingTorque = 170f;
        [SerializeField] [Min(0.5f)] private float maxForwardSpeed = 12f;
        [SerializeField] [Min(0.5f)] private float maxReverseSpeed = 5f;
        [SerializeField] [Min(0.05f)] private float brakeToReverseSpeedThreshold = 0.45f;
        [SerializeField] [Min(0.1f)] private float reverseExitSpeedThreshold = 0.75f;
        [SerializeField] [Tooltip("-1 rotates wheels clockwise for rightward forward travel in Unity 2D.")] private float forwardMotorSpeedSign = -1f;
        [SerializeField] private AnimationCurve torqueSpeedCurve = DefaultTorqueCurve();

        [Header("Suspension")]
        [SerializeField] [Range(1f, 20f)] private float frontSuspensionFrequency = 4.0f;
        [SerializeField] [Range(1f, 20f)] private float rearSuspensionFrequency = 4.0f;
        [SerializeField] [Range(0.1f, 1.5f)] private float frontDampingRatio = 0.7f;
        [SerializeField] [Range(0.1f, 1.5f)] private float rearDampingRatio = 0.7f;
        [SerializeField] [Range(45f, 135f)] private float suspensionAngle = 90f;
        [SerializeField] private Vector2 frontWheelAnchorOffset = new Vector2(0.95f, -0.52f);
        [SerializeField] private Vector2 rearWheelAnchorOffset = new Vector2(-0.95f, -0.52f);

        [Header("Airborne Control")]
        [SerializeField] [Min(0f)] private float airRotationTorque = 18f;
        [SerializeField] [Min(10f)] private float maxAirAngularVelocity = 220f;
        [SerializeField] [Min(0.5f)] private float airControlResponse = 8f;

        [Header("Ground Detection")]
        [SerializeField] private LayerMask groundLayerMask = 1 << 6;
        [SerializeField] [Range(0f, 0.25f)] private float groundedGracePeriod = 0.08f;
        [SerializeField] [Range(-1f, 0.9f)] private float minGroundNormalY = 0.15f;

        [Header("Input Priority")]
        [SerializeField] private SimultaneousInputPriority simultaneousInputPriority = SimultaneousInputPriority.BrakePriority;

        public string VehicleId => vehicleId;
        public string DisplayName => displayName;
        public string Description => description;
        public GameObject VehiclePrefab => vehiclePrefab;
        public Sprite PreviewSprite => previewSprite;
        public int UnlockCost => unlockCost;
        public float FuelCapacity => fuelCapacity;
        public float BaseFuelDrainPerSecond => baseFuelDrainPerSecond;
        public float ThrottleFuelDrainPerSecond => throttleFuelDrainPerSecond;
        public float EnginePitchBase => enginePitchBase;
        public float EnginePitchMax => enginePitchMax;
        public bool IsElectricEngine => isElectricEngine;
        public Vector2 ExhaustLocalOffset => exhaustLocalOffset;
        public float ChassisMass => chassisMass;
        public float GravityScale => gravityScale;
        public Vector2 CenterOfMassOffset => centerOfMassOffset;
        public float ChassisLinearDamping => chassisLinearDamping;
        public float ChassisAngularDamping => chassisAngularDamping;
        public PhysicsMaterial2D ChassisMaterial => chassisMaterial;
        public float FrontWheelMass => frontWheelMass;
        public float RearWheelMass => rearWheelMass;
        public float FrontWheelRadius => frontWheelRadius;
        public float RearWheelRadius => rearWheelRadius;
        public float WheelLinearDamping => wheelLinearDamping;
        public float WheelAngularDamping => wheelAngularDamping;
        public PhysicsMaterial2D TireMaterial => tireMaterial;
        public VehicleDrivetrainMode DrivetrainMode => drivetrainMode;
        public float MaxMotorSpeed => maxMotorSpeed;
        public float MaxMotorTorque => maxMotorTorque;
        public float AccelerationResponse => accelerationResponse;
        public float ReverseTorque => reverseTorque;
        public float BrakingTorque => brakingTorque;
        public float MaxForwardSpeed => maxForwardSpeed;
        public float MaxReverseSpeed => maxReverseSpeed;
        public float BrakeToReverseSpeedThreshold => brakeToReverseSpeedThreshold;
        public float ReverseExitSpeedThreshold => reverseExitSpeedThreshold;
        public float ForwardMotorSpeedSign => forwardMotorSpeedSign >= 0f ? 1f : -1f;
        public AnimationCurve TorqueSpeedCurve => torqueSpeedCurve;
        public float FrontSuspensionFrequency => frontSuspensionFrequency;
        public float RearSuspensionFrequency => rearSuspensionFrequency;
        public float FrontDampingRatio => frontDampingRatio;
        public float RearDampingRatio => rearDampingRatio;
        public float SuspensionAngle => suspensionAngle;
        public Vector2 FrontWheelAnchorOffset => frontWheelAnchorOffset;
        public Vector2 RearWheelAnchorOffset => rearWheelAnchorOffset;
        public float AirRotationTorque => airRotationTorque;
        public float MaxAirAngularVelocity => maxAirAngularVelocity;
        public float AirControlResponse => airControlResponse;
        public LayerMask GroundLayerMask => groundLayerMask;
        public float GroundedGracePeriod => groundedGracePeriod;
        public float MinGroundNormalY => minGroundNormalY;
        public SimultaneousInputPriority SimultaneousInputPriority => simultaneousInputPriority;

        public float EvaluateTorqueMultiplier(float speedRatio01)
        {
            if (torqueSpeedCurve == null || torqueSpeedCurve.length == 0)
            {
                return 1f;
            }

            return Mathf.Clamp(torqueSpeedCurve.Evaluate(Mathf.Clamp01(speedRatio01)), 0.1f, 1.5f);
        }

        public bool Validate(out string errorMessage)
        {
            if (string.IsNullOrWhiteSpace(vehicleId))
            {
                errorMessage = "VehicleId must not be empty.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                errorMessage = "DisplayName must not be empty.";
                return false;
            }

            if (chassisMass <= 0f || frontWheelMass <= 0f || rearWheelMass <= 0f)
            {
                errorMessage = "Chassis and wheel masses must be strictly positive.";
                return false;
            }

            if (frontWheelRadius <= 0f || rearWheelRadius <= 0f)
            {
                errorMessage = "Wheel radii must be strictly positive.";
                return false;
            }

            if (chassisLinearDamping < 0f || chassisAngularDamping < 0f || wheelLinearDamping < 0f || wheelAngularDamping < 0f)
            {
                errorMessage = "Linear and angular damping values must be non-negative.";
                return false;
            }

            if (maxMotorSpeed <= 0f || maxMotorTorque <= 0f || reverseTorque <= 0f || brakingTorque <= 0f)
            {
                errorMessage = "Motor speed and torque values must be strictly positive.";
                return false;
            }

            if (maxForwardSpeed <= 0f || maxReverseSpeed <= 0f)
            {
                errorMessage = "Maximum forward and reverse speeds must be strictly positive.";
                return false;
            }

            if (frontSuspensionFrequency <= 0f || rearSuspensionFrequency <= 0f)
            {
                errorMessage = "Suspension frequencies must be strictly positive.";
                return false;
            }

            if (frontDampingRatio <= 0f || frontDampingRatio > 2f || rearDampingRatio <= 0f || rearDampingRatio > 2f)
            {
                errorMessage = "Suspension damping ratios must be in (0, 2].";
                return false;
            }

            if (brakeToReverseSpeedThreshold < 0f || reverseExitSpeedThreshold < brakeToReverseSpeedThreshold)
            {
                errorMessage = "ReverseExitSpeedThreshold must be >= BrakeToReverseSpeedThreshold >= 0.";
                return false;
            }

            if (airRotationTorque < 0f || maxAirAngularVelocity <= 0f)
            {
                errorMessage = "Air rotation torque must be non-negative and max air angular velocity must be positive.";
                return false;
            }

            if (groundedGracePeriod < 0f)
            {
                errorMessage = "GroundedGracePeriod must be non-negative.";
                return false;
            }

            if (unlockCost < 0 || fuelCapacity <= 0f || baseFuelDrainPerSecond <= 0f || throttleFuelDrainPerSecond < 0f)
            {
                errorMessage = "UnlockCost must be non-negative and fuel settings must be valid.";
                return false;
            }

            errorMessage = string.Empty;
            return true;
        }

        public static VehicleConfig CreateRuntimeInstance(
            string id = "jeep_test",
            string name = "Test Jeep",
            float chassisMass = 2.0f,
            float wheelMass = 0.5f,
            float wheelRadius = 0.38f,
            VehicleDrivetrainMode drivetrain = VehicleDrivetrainMode.RearWheelDrive,
            float maxMotorSpeed = 1000f,
            float maxMotorTorque = 150f,
            float maxForwardSpeed = 12f,
            float maxReverseSpeed = 5f,
            float suspensionFrequency = 4f,
            float suspensionDamping = 0.7f)
        {
            VehicleConfig cfg = CreateInstance<VehicleConfig>();
            cfg.vehicleId = id;
            cfg.displayName = name;
            cfg.chassisMass = chassisMass;
            cfg.frontWheelMass = wheelMass;
            cfg.rearWheelMass = wheelMass;
            cfg.frontWheelRadius = wheelRadius;
            cfg.rearWheelRadius = wheelRadius;
            cfg.drivetrainMode = drivetrain;
            cfg.maxMotorSpeed = maxMotorSpeed;
            cfg.maxMotorTorque = maxMotorTorque;
            cfg.maxForwardSpeed = maxForwardSpeed;
            cfg.maxReverseSpeed = maxReverseSpeed;
            cfg.frontSuspensionFrequency = suspensionFrequency;
            cfg.rearSuspensionFrequency = suspensionFrequency;
            cfg.frontDampingRatio = suspensionDamping;
            cfg.rearDampingRatio = suspensionDamping;
            cfg.torqueSpeedCurve = DefaultTorqueCurve();
            return cfg;
        }

        private static AnimationCurve DefaultTorqueCurve()
        {
            return new AnimationCurve(
                new Keyframe(0f, 1.0f),
                new Keyframe(0.55f, 0.95f),
                new Keyframe(0.85f, 0.72f),
                new Keyframe(1f, 0.45f));
        }

        private void OnValidate()
        {
            chassisMass = Mathf.Max(0.1f, chassisMass);
            frontWheelMass = Mathf.Max(0.05f, frontWheelMass);
            rearWheelMass = Mathf.Max(0.05f, rearWheelMass);
            frontWheelRadius = Mathf.Max(0.05f, frontWheelRadius);
            rearWheelRadius = Mathf.Max(0.05f, rearWheelRadius);
            chassisLinearDamping = Mathf.Max(0f, chassisLinearDamping);
            chassisAngularDamping = Mathf.Max(0f, chassisAngularDamping);
            wheelLinearDamping = Mathf.Max(0f, wheelLinearDamping);
            wheelAngularDamping = Mathf.Max(0f, wheelAngularDamping);
            maxMotorSpeed = Mathf.Max(10f, maxMotorSpeed);
            maxMotorTorque = Mathf.Max(1f, maxMotorTorque);
            reverseTorque = Mathf.Max(1f, reverseTorque);
            brakingTorque = Mathf.Max(1f, brakingTorque);
            maxForwardSpeed = Mathf.Max(0.5f, maxForwardSpeed);
            maxReverseSpeed = Mathf.Max(0.5f, maxReverseSpeed);
            reverseExitSpeedThreshold = Mathf.Max(brakeToReverseSpeedThreshold, reverseExitSpeedThreshold);
            frontSuspensionFrequency = Mathf.Clamp(frontSuspensionFrequency, 1f, 20f);
            rearSuspensionFrequency = Mathf.Clamp(rearSuspensionFrequency, 1f, 20f);
            frontDampingRatio = Mathf.Clamp(frontDampingRatio, 0.1f, 1.5f);
            rearDampingRatio = Mathf.Clamp(rearDampingRatio, 0.1f, 1.5f);
            forwardMotorSpeedSign = forwardMotorSpeedSign >= 0f ? 1f : -1f;
        }
    }
}
