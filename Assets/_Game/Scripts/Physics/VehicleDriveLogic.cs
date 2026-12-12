using System;
using HillRacing.Configuration;
using HillRacing.Input;

namespace HillRacing.Physics
{
    public enum VehicleDriveMode
    {
        Coasting = 0,
        AcceleratingForward = 1,
        Braking = 2,
        Reversing = 3
    }

    public readonly struct WheelMotorCommand
    {
        public bool UseMotor { get; }
        public float TargetMotorSpeed { get; }
        public float MaxMotorTorque { get; }
        public VehicleDriveMode DriveMode { get; }

        public WheelMotorCommand(bool useMotor, float targetMotorSpeed, float maxMotorTorque, VehicleDriveMode driveMode)
        {
            UseMotor = useMotor;
            TargetMotorSpeed = targetMotorSpeed;
            MaxMotorTorque = maxMotorTorque;
            DriveMode = driveMode;
        }
    }

    public sealed class VehicleDriveLogic
    {
        private const float RadToDeg = 57.2957795f;

        private VehicleDriveMode currentMode = VehicleDriveMode.Coasting;
        private float smoothedThrottle;
        private float smoothedBrake;

        public VehicleDriveMode CurrentMode => currentMode;
        public float SmoothedThrottle => smoothedThrottle;
        public float SmoothedBrake => smoothedBrake;

        public void Reset()
        {
            currentMode = VehicleDriveMode.Coasting;
            smoothedThrottle = 0f;
            smoothedBrake = 0f;
        }

        public static bool IsWheelDriven(VehicleDrivetrainMode drivetrain, bool isFrontWheel, bool isRearWheel)
        {
            switch (drivetrain)
            {
                case VehicleDrivetrainMode.FrontWheelDrive:
                    return isFrontWheel;
                case VehicleDrivetrainMode.RearWheelDrive:
                    return isRearWheel;
                case VehicleDrivetrainMode.AllWheelDrive:
                    return isFrontWheel || isRearWheel;
                default:
                    return isRearWheel;
            }
        }

        public static float ComputeSpeedLimitedMotorSpeed(
            float configuredMaxMotorSpeed,
            float maxLinearSpeed,
            float wheelRadius)
        {
            if (wheelRadius <= 0.001f || maxLinearSpeed <= 0f || configuredMaxMotorSpeed <= 0f)
            {
                return 0f;
            }

            float linearEquivalentDegPerSec = (maxLinearSpeed / wheelRadius) * RadToDeg;
            return Math.Min(configuredMaxMotorSpeed, linearEquivalentDegPerSec);
        }

        public WheelMotorCommand Evaluate(
            VehicleInputState input,
            float forwardSpeed,
            float fixedDeltaTime,
            float maxMotorSpeed,
            float maxMotorTorque,
            float reverseTorque,
            float brakingTorque,
            float accelerationResponse,
            float maxForwardSpeed,
            float maxReverseSpeed,
            float wheelRadius,
            float brakeToReverseThreshold,
            float reverseExitThreshold,
            float forwardMotorSign,
            float torqueCurveMultiplier = 1f)
        {
            float dt = Math.Max(0f, fixedDeltaTime);
            float response = Math.Max(0.5f, accelerationResponse);
            float rampStep = Math.Min(1f, response * dt);

            smoothedThrottle = MoveToward(smoothedThrottle, input.Throttle, rampStep);
            smoothedBrake = MoveToward(smoothedBrake, input.Brake, rampStep);

            float sign = forwardMotorSign >= 0f ? 1f : -1f;

            // Braking / Reverse handling with hysteresis to avoid rapid mode flickering near zero speed.
            if (input.HasBrake)
            {
                if (currentMode == VehicleDriveMode.Reversing)
                {
                    if (forwardSpeed > reverseExitThreshold)
                    {
                        currentMode = VehicleDriveMode.Braking;
                    }
                }
                else
                {
                    if (forwardSpeed <= brakeToReverseThreshold)
                    {
                        currentMode = VehicleDriveMode.Reversing;
                    }
                    else
                    {
                        currentMode = VehicleDriveMode.Braking;
                    }
                }

                if (currentMode == VehicleDriveMode.Braking)
                {
                    float torque = Math.Max(0f, brakingTorque * smoothedBrake);
                    return new WheelMotorCommand(
                        useMotor: true,
                        targetMotorSpeed: 0f,
                        maxMotorTorque: torque,
                        driveMode: VehicleDriveMode.Braking);
                }

                // Reversing
                float reverseSpeedLimitDeg = ComputeSpeedLimitedMotorSpeed(maxMotorSpeed, maxReverseSpeed, wheelRadius);
                float reverseSpeedRatio = maxReverseSpeed > 0.01f
                    ? Clamp01(Math.Abs(Math.Min(0f, forwardSpeed)) / maxReverseSpeed)
                    : 0f;

                if (reverseSpeedRatio >= 0.995f)
                {
                    return new WheelMotorCommand(
                        useMotor: false,
                        targetMotorSpeed: 0f,
                        maxMotorTorque: 0f,
                        driveMode: VehicleDriveMode.Reversing);
                }

                float reverseTargetDeg = -sign * reverseSpeedLimitDeg * smoothedBrake;
                float revTorque = Math.Max(0f, reverseTorque * smoothedBrake * (1f - (0.35f * reverseSpeedRatio)));
                return new WheelMotorCommand(
                    useMotor: true,
                    targetMotorSpeed: reverseTargetDeg,
                    maxMotorTorque: revTorque,
                    driveMode: VehicleDriveMode.Reversing);
            }

            // Forward Acceleration
            if (input.HasThrottle)
            {
                currentMode = VehicleDriveMode.AcceleratingForward;

                float forwardSpeedLimitDeg = ComputeSpeedLimitedMotorSpeed(maxMotorSpeed, maxForwardSpeed, wheelRadius);

                if (forwardSpeed >= maxForwardSpeed)
                {
                    // Allow natural coasting once above top forward speed (e.g., downhill).
                    return new WheelMotorCommand(
                        useMotor: false,
                        targetMotorSpeed: 0f,
                        maxMotorTorque: 0f,
                        driveMode: VehicleDriveMode.AcceleratingForward);
                }

                float targetDeg = sign * forwardSpeedLimitDeg * smoothedThrottle;
                float torque = Math.Max(0f, maxMotorTorque * smoothedThrottle * Math.Max(0.1f, torqueCurveMultiplier));
                return new WheelMotorCommand(
                    useMotor: true,
                    targetMotorSpeed: targetDeg,
                    maxMotorTorque: torque,
                    driveMode: VehicleDriveMode.AcceleratingForward);
            }

            // Natural coasting: disable motor so wheels roll freely with physical resistance.
            currentMode = VehicleDriveMode.Coasting;
            return new WheelMotorCommand(
                useMotor: false,
                targetMotorSpeed: 0f,
                maxMotorTorque: 0f,
                driveMode: VehicleDriveMode.Coasting);
        }

        public static float ComputeAirControlTorque(
            VehicleInputState resolvedInput,
            float currentAngularVelocityDegPerSec,
            float airRotationTorque,
            float maxAirAngularVelocity)
        {
            if (airRotationTorque <= 0f || maxAirAngularVelocity <= 0f)
            {
                return 0f;
            }

            // Gas rotates nose up (+Z CCW in Unity 2D), Brake rotates nose down (-Z CW).
            float direction = resolvedInput.Throttle - resolvedInput.Brake;
            if (Math.Abs(direction) <= VehicleInputState.InputDeadzone)
            {
                return 0f;
            }

            if (direction > 0f && currentAngularVelocityDegPerSec >= maxAirAngularVelocity)
            {
                return 0f;
            }

            if (direction < 0f && currentAngularVelocityDegPerSec <= -maxAirAngularVelocity)
            {
                return 0f;
            }

            float speedFactor = 1f - Clamp01(Math.Abs(currentAngularVelocityDegPerSec) / maxAirAngularVelocity) * 0.22f;
            return direction * airRotationTorque * speedFactor;
        }

        private static float MoveToward(float current, float target, float maxDelta)
        {
            if (Math.Abs(target - current) <= maxDelta)
            {
                return target;
            }

            return current + Math.Sign(target - current) * maxDelta;
        }

        private static float Clamp01(float value)
        {
            if (float.IsNaN(value) || value < 0f)
            {
                return 0f;
            }

            return value > 1f ? 1f : value;
        }
    }
}
