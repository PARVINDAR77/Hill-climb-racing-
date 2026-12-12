using HillRacing.Configuration;
using HillRacing.Input;
using UnityEngine;

namespace HillRacing.Physics
{
    public sealed class AirRotationController : MonoBehaviour
    {
        [SerializeField] private Rigidbody2D chassisRigidbody;

        private float smoothedAirTorque;

        public float AppliedAirTorque { get; private set; }

        public void Configure(Rigidbody2D chassisBody)
        {
            chassisRigidbody = chassisBody;
        }

        public void ResetState()
        {
            smoothedAirTorque = 0f;
            AppliedAirTorque = 0f;
        }

        public void StepAirControl(
            VehicleConfig config,
            VehicleInputState resolvedInput,
            bool isAirborne,
            float fixedDeltaTime,
            float airTorqueOverride = -1f)
        {
            StepAirControl(config, resolvedInput, isAirborne ? 0 : 2, fixedDeltaTime, airTorqueOverride);
        }

        public void StepAirControl(
            VehicleConfig config,
            VehicleInputState resolvedInput,
            int groundedWheelCount,
            float fixedDeltaTime,
            float airTorqueOverride = -1f)
        {
            if (config == null || chassisRigidbody == null)
            {
                smoothedAirTorque = 0f;
                AppliedAirTorque = 0f;
                return;
            }

            float effectiveAirTorque = airTorqueOverride >= 0f ? airTorqueOverride : config.AirRotationTorque;
            float maxAngVel = config.MaxAirAngularVelocity;
            float signedAngle = Mathf.DeltaAngle(0f, chassisRigidbody.rotation);
            float gravityRatio = Mathf.Abs(UnityEngine.Physics2D.gravity.y) / 9.81f;
            float gravityFactor = Mathf.Clamp(Mathf.Sqrt(Mathf.Max(0.12f, gravityRatio)), 0.45f, 1.15f);

            // Both wheels firmly planted: never inject artificial air-flip torque that can overpower gravity at launch.
            if (groundedWheelCount >= 2)
            {
                smoothedAirTorque = 0f;
                AppliedAirTorque = 0f;
                return;
            }

            float authorityScale;
            float activeMaxAngVel;

            if (groundedWheelCount == 1)
            {
                // One wheel on ground (wheelie / crest takeoff):
                // - Always allow Brake to pull a nose-high wheelie cleanly back down.
                // - Only allow gentle Gas nose-lift when actually moving forward at speed and below 28 deg,
                //   preventing lightweight RWD bikes from looping backward and spinning in place from launch!
                float direction = resolvedInput.Throttle - resolvedInput.Brake;
                float horizontalSpeed = Mathf.Abs(chassisRigidbody.linearVelocity.x);

                if (direction > 0.05f && (signedAngle >= 28f || horizontalSpeed < 3.2f))
                {
                    // Gentle anti-loop wheelie stabilization if already pitched steep while grounded.
                    if (signedAngle > 48f && chassisRigidbody.angularVelocity > 35f)
                    {
                        chassisRigidbody.angularVelocity = Mathf.MoveTowards(
                            chassisRigidbody.angularVelocity,
                            35f,
                            240f * fixedDeltaTime);
                    }

                    smoothedAirTorque = 0f;
                    AppliedAirTorque = 0f;
                    return;
                }

                authorityScale = (direction < -0.05f ? 0.34f : 0.16f) * gravityFactor;
                activeMaxAngVel = Mathf.Min(180f, maxAngVel * 0.48f);
            }
            else
            {
                // Fully airborne: smooth gravity- & inertia-balanced flip control (Gas = Back Flip, Brake = Front Flip).
                float inertia = chassisRigidbody.inertia;
                float inertiaFactor = inertia > 0.05f ? Mathf.Clamp(inertia / 1.85f, 0.55f, 1.35f) : 1.0f;
                float speedMag = chassisRigidbody.linearVelocity.magnitude;
                float lowSpeedGuard = speedMag < 1.35f ? 0.42f : 1.0f;

                authorityScale = gravityFactor * inertiaFactor * lowSpeedGuard;
                activeMaxAngVel = speedMag < 1.35f ? Mathf.Min(190f, maxAngVel) : maxAngVel;

                // Clean rotational damping when neither pedal is held mid-air (critical on low-gravity Moon!).
                if (Mathf.Abs(resolvedInput.Throttle - resolvedInput.Brake) <= VehicleInputState.InputDeadzone)
                {
                    chassisRigidbody.angularVelocity = Mathf.MoveTowards(
                        chassisRigidbody.angularVelocity,
                        0f,
                        135f * fixedDeltaTime);
                }
            }

            float scaledTorque = effectiveAirTorque * authorityScale;
            float targetTorque = VehicleDriveLogic.ComputeAirControlTorque(
                resolvedInput,
                chassisRigidbody.angularVelocity,
                scaledTorque,
                activeMaxAngVel);

            float blend = Mathf.Clamp01(config.AirControlResponse * fixedDeltaTime);
            smoothedAirTorque = Mathf.Lerp(smoothedAirTorque, targetTorque, blend);
            AppliedAirTorque = smoothedAirTorque;

            if (Mathf.Abs(smoothedAirTorque) > 0.001f)
            {
                chassisRigidbody.AddTorque(smoothedAirTorque, ForceMode2D.Force);
            }

            if (groundedWheelCount <= 0 && Mathf.Abs(chassisRigidbody.angularVelocity) > activeMaxAngVel)
            {
                chassisRigidbody.angularVelocity = Mathf.Sign(chassisRigidbody.angularVelocity) * activeMaxAngVel;
            }
        }
    }
}
