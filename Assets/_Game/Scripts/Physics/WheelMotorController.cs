using HillRacing.Configuration;
using HillRacing.Input;
using HillRacing.Upgrades;
using UnityEngine;

namespace HillRacing.Physics
{
    public sealed class WheelMotorController : MonoBehaviour
    {
        [SerializeField] private VehicleSuspension vehicleSuspension;

        private readonly VehicleDriveLogic driveLogic = new VehicleDriveLogic();

        public VehicleDriveMode CurrentDriveMode => driveLogic.CurrentMode;
        public float CommandedMotorSpeed { get; private set; }
        public float CommandedMotorTorque { get; private set; }
        public bool IsMotorEngaged { get; private set; }

        public void Configure(VehicleSuspension suspension)
        {
            vehicleSuspension = suspension;
        }

        public void ResetMotorState()
        {
            driveLogic.Reset();
            CommandedMotorSpeed = 0f;
            CommandedMotorTorque = 0f;
            IsMotorEngaged = false;

            if (vehicleSuspension == null || vehicleSuspension.WheelSlots == null)
            {
                return;
            }

            WheelSuspensionSlot[] slots = vehicleSuspension.WheelSlots;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].wheelJoint != null)
                {
                    slots[i].wheelJoint.useMotor = false;
                }
            }
        }

        public void StepMotor(VehicleConfig config, VehicleInputState input, float forwardSpeed, float fixedDeltaTime)
        {
            StepMotor(config, VehicleRuntimeStats.FromBaseConfig(config), input, forwardSpeed, fixedDeltaTime);
        }

        public void StepMotor(
            VehicleConfig config,
            VehicleRuntimeStats runtimeStats,
            VehicleInputState input,
            float forwardSpeed,
            float fixedDeltaTime)
        {
            if (config == null || vehicleSuspension == null || vehicleSuspension.WheelSlots == null)
            {
                return;
            }

            float effectiveMaxSpeed = runtimeStats.MaxForwardSpeed > 0.1f ? runtimeStats.MaxForwardSpeed : config.MaxForwardSpeed;
            float effectiveMotorSpeed = runtimeStats.MaxMotorSpeed > 1f ? runtimeStats.MaxMotorSpeed : config.MaxMotorSpeed;
            float effectiveMotorTorque = runtimeStats.MaxMotorTorque > 1f ? runtimeStats.MaxMotorTorque : config.MaxMotorTorque;
            float effectiveAccel = runtimeStats.AccelerationResponse > 0.1f ? runtimeStats.AccelerationResponse : config.AccelerationResponse;
            VehicleDrivetrainMode effectiveDrivetrain = runtimeStats.EffectiveDrivetrainMode;

            float avgWheelRadius = (config.FrontWheelRadius + config.RearWheelRadius) * 0.5f;
            float speedRatio = effectiveMaxSpeed > 0.01f
                ? Mathf.Clamp01(Mathf.Max(0f, forwardSpeed) / effectiveMaxSpeed)
                : 0f;
            float curveMultiplier = config.EvaluateTorqueMultiplier(speedRatio);

            WheelMotorCommand command = driveLogic.Evaluate(
                input: input,
                forwardSpeed: forwardSpeed,
                fixedDeltaTime: fixedDeltaTime,
                maxMotorSpeed: effectiveMotorSpeed,
                maxMotorTorque: effectiveMotorTorque,
                reverseTorque: config.ReverseTorque,
                brakingTorque: config.BrakingTorque,
                accelerationResponse: effectiveAccel,
                maxForwardSpeed: effectiveMaxSpeed,
                maxReverseSpeed: config.MaxReverseSpeed,
                wheelRadius: avgWheelRadius,
                brakeToReverseThreshold: config.BrakeToReverseSpeedThreshold,
                reverseExitThreshold: config.ReverseExitSpeedThreshold,
                forwardMotorSign: config.ForwardMotorSpeedSign,
                torqueCurveMultiplier: curveMultiplier);

            CommandedMotorSpeed = command.TargetMotorSpeed;
            CommandedMotorTorque = command.MaxMotorTorque;
            IsMotorEngaged = command.UseMotor;

            WheelSuspensionSlot[] slots = vehicleSuspension.WheelSlots;
            bool isBraking = command.DriveMode == VehicleDriveMode.Braking;

            for (int i = 0; i < slots.Length; i++)
            {
                WheelSuspensionSlot slot = slots[i];
                if (slot.wheelJoint == null)
                {
                    continue;
                }

                bool isFront = slot.role == WheelRole.Front;
                bool isRear = slot.role == WheelRole.Rear;
                bool shouldDrive = isBraking || VehicleDriveLogic.IsWheelDriven(effectiveDrivetrain, isFront, isRear);

                if (command.UseMotor && shouldDrive)
                {
                    JointMotor2D motor = slot.wheelJoint.motor;
                    motor.motorSpeed = command.TargetMotorSpeed;
                    motor.maxMotorTorque = isBraking ? command.MaxMotorTorque * 0.7f : command.MaxMotorTorque;
                    slot.wheelJoint.motor = motor;
                    slot.wheelJoint.useMotor = true;
                }
                else
                {
                    slot.wheelJoint.useMotor = false;
                }
            }
        }

        public float GetWheelAngularVelocity(WheelRole role)
        {
            if (vehicleSuspension == null || vehicleSuspension.WheelSlots == null)
            {
                return 0f;
            }

            WheelSuspensionSlot[] slots = vehicleSuspension.WheelSlots;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].role == role && slots[i].wheelRigidbody != null)
                {
                    return slots[i].wheelRigidbody.angularVelocity;
                }
            }

            return 0f;
        }
    }
}
