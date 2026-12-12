using System.Text;
using HillRacing.Physics;
using HillRacing.Vehicles;
using TMPro;
using UnityEngine;

namespace HillRacing.UI.Controls
{
    public sealed class VehicleDebugOverlay : MonoBehaviour
    {
        [SerializeField] private TMP_Text telemetryText;
        [SerializeField] private VehicleController vehicle;
        [SerializeField] [Range(0.05f, 0.5f)] private float refreshIntervalSeconds = 0.1f;

        private readonly StringBuilder builder = new StringBuilder(384);
        private float refreshTimer;

        public void SetVehicle(VehicleController targetVehicle)
        {
            vehicle = targetVehicle;
            refreshTimer = refreshIntervalSeconds;
        }

        private void Update()
        {
            if (telemetryText == null || vehicle == null || !vehicle.IsInitialized)
            {
                return;
            }

            refreshTimer += Time.unscaledDeltaTime;
            if (refreshTimer < refreshIntervalSeconds)
            {
                return;
            }

            refreshTimer = 0f;
            RebuildTelemetryText();
        }

        private void RebuildTelemetryText()
        {
            float forwardSpeed = vehicle.ForwardSpeed;
            float reverseSpeed = forwardSpeed < 0f ? -forwardSpeed : 0f;
            float fwdDisplay = forwardSpeed > 0f ? forwardSpeed : 0f;

            VehicleGroundState ground = vehicle.GroundState;
            WheelMotorController motor = vehicle.MotorController;
            VehicleSuspension susp = vehicle.Suspension;

            builder.Clear();
            builder.Append("DEV PHYSICS TELEMETRY\n");
            builder.Append("Fwd: ").Append(fwdDisplay.ToString("F2")).Append(" u/s | Rev: ").Append(reverseSpeed.ToString("F2")).Append(" u/s\n");
            builder.Append("Angle: ").Append(vehicle.ChassisAngleDegrees.ToString("F1")).Append(" deg | AngVel: ").Append(vehicle.ChassisAngularVelocity.ToString("F1")).Append("\n");

            if (motor != null)
            {
                builder.Append("FrontW: ").Append(motor.GetWheelAngularVelocity(WheelRole.Front).ToString("F0"))
                    .Append(" | RearW: ").Append(motor.GetWheelAngularVelocity(WheelRole.Rear).ToString("F0")).Append(" d/s\n");
                builder.Append("Mode: ").Append(motor.CurrentDriveMode)
                    .Append(" | Drive: ").Append(vehicle.Config != null ? vehicle.Config.DrivetrainMode.ToString() : "N/A").Append("\n");
                builder.Append("MotorSpd: ").Append(motor.CommandedMotorSpeed.ToString("F0"))
                    .Append(" | Torque: ").Append(motor.CommandedMotorTorque.ToString("F0")).Append("\n");
            }

            builder.Append("Gas: ").Append(vehicle.CurrentInput.Throttle.ToString("F2"))
                .Append(" | Brake: ").Append(vehicle.CurrentInput.Brake.ToString("F2")).Append("\n");

            if (ground != null)
            {
                builder.Append("Ground: ").Append(ground.ContactState)
                    .Append(" (F:").Append(ground.IsFrontGrounded ? "1" : "0")
                    .Append(" R:").Append(ground.IsRearGrounded ? "1" : "0").Append(")\n");
            }

            if (susp != null)
            {
                builder.Append("Susp F: ").Append(susp.GetSuspensionDisplacement(WheelRole.Front).ToString("F2"))
                    .Append(" | R: ").Append(susp.GetSuspensionDisplacement(WheelRole.Rear).ToString("F2"));
            }

            telemetryText.text = builder.ToString();
        }
    }
}
