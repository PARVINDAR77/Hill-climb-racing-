using HillRacing.Audio;
using HillRacing.Configuration;
using HillRacing.Core;
using HillRacing.Physics;
using HillRacing.Vehicles;
using UnityEngine;

namespace HillRacing.Effects
{
    public sealed class VehicleEffectsController : MonoBehaviour
    {
        [SerializeField] private ParticlePool particlePool;
        [SerializeField] [Range(0.03f, 0.4f)] private float dustEmitInterval = 0.08f;
        [SerializeField] [Range(0.08f, 0.6f)] private float exhaustEmitInterval = 0.22f;

        private VehicleController vehicle;
        private Color surfaceDustTint = new Color(0.70f, 0.50f, 0.30f, 0.72f);
        private float dustTimer;
        private float exhaustTimer;
        private bool wasAirborne;
        private float peakAirborneFallSpeed;

        public void Bind(VehicleController activeVehicle, ParticlePool pool, Color dustTint)
        {
            vehicle = activeVehicle;
            if (pool != null)
            {
                particlePool = pool;
            }

            surfaceDustTint = dustTint;
            dustTimer = 0f;
            exhaustTimer = 0f;
            wasAirborne = false;
            peakAirborneFallSpeed = 0f;
        }

        public void EmitCoinPickup(Vector3 worldPos)
        {
            particlePool?.EmitBurst(
                PooledEffectType.CoinSparkle,
                worldPos,
                baseCount: 5,
                tint: new Color(1.0f, 0.88f, 0.25f, 0.95f),
                baseVelocity: new Vector2(0f, 1.2f),
                spreadSpeed: 2.2f,
                lifetime: 0.40f,
                startScale: 0.22f,
                endScale: 0.05f);
        }

        public void EmitFuelPickup(Vector3 worldPos)
        {
            particlePool?.EmitBurst(
                PooledEffectType.FuelGlow,
                worldPos,
                baseCount: 7,
                tint: new Color(1.0f, 0.35f, 0.25f, 0.95f),
                baseVelocity: new Vector2(0f, 1.4f),
                spreadSpeed: 2.5f,
                lifetime: 0.48f,
                startScale: 0.28f,
                endScale: 0.08f);
        }

        public void EmitCrashBurst(Vector3 worldPos)
        {
            particlePool?.EmitBurst(
                PooledEffectType.CrashBurst,
                worldPos,
                baseCount: 10,
                tint: new Color(0.95f, 0.55f, 0.22f, 0.95f),
                baseVelocity: new Vector2(0f, 1.6f),
                spreadSpeed: 3.4f,
                lifetime: 0.55f,
                startScale: 0.30f,
                endScale: 0.75f);
        }

        private void Update()
        {
            if (vehicle == null || !vehicle.IsInitialized || particlePool == null || Time.deltaTime <= 0f)
            {
                return;
            }

            float dt = Time.deltaTime;
            bool isAirborne = vehicle.GroundState != null && vehicle.GroundState.IsAirborne;

            if (isAirborne)
            {
                wasAirborne = true;
                if (vehicle.VerticalSpeed < peakAirborneFallSpeed)
                {
                    peakAirborneFallSpeed = vehicle.VerticalSpeed;
                }
            }
            else if (wasAirborne)
            {
                wasAirborne = false;
                if (Mathf.Abs(peakAirborneFallSpeed) > 3.5f)
                {
                    EmitLandingDust();
                    AppServices.Audio?.PlaySfx(SoundEffectId.LandingImpact, Mathf.Clamp01(Mathf.Abs(peakAirborneFallSpeed) / 10f));
                }

                peakAirborneFallSpeed = 0f;
            }

            // Tire dust when driving quickly or hard-braking on the ground
            dustTimer -= dt;
            bool hardBraking = !isAirborne && vehicle.CurrentInput.HasBrake && Mathf.Abs(vehicle.ForwardSpeed) > 3.2f;
            if (!isAirborne && Mathf.Abs(vehicle.ForwardSpeed) > 2.4f && dustTimer <= 0f)
            {
                dustTimer = hardBraking ? dustEmitInterval * 0.6f : dustEmitInterval;
                EmitTireDust();
            }

            // Exhaust smoke puffs for combustion engines while fuel is available
            exhaustTimer -= dt;
            if (vehicle.Config != null && !vehicle.Config.IsElectricEngine && vehicle.HasFuel && exhaustTimer <= 0f)
            {
                bool accelerating = vehicle.CurrentInput.Throttle > 0.1f;
                exhaustTimer = accelerating ? exhaustEmitInterval * 0.65f : exhaustEmitInterval * 1.4f;
                EmitExhaustSmoke(accelerating);
            }
        }

        private void EmitTireDust()
        {
            if (vehicle.Suspension == null || vehicle.Suspension.WheelSlots == null)
            {
                return;
            }

            WheelSuspensionSlot[] slots = vehicle.Suspension.WheelSlots;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].wheelRigidbody == null)
                {
                    continue;
                }

                Vector3 wheelPos = slots[i].wheelRigidbody.transform.position;
                float radius = slots[i].wheelCollider != null ? slots[i].wheelCollider.radius : 0.35f;
                Vector3 contactPos = wheelPos + Vector3.down * (radius * 0.85f);
                particlePool.EmitBurst(
                    PooledEffectType.TireDust,
                    contactPos,
                    baseCount: 2,
                    tint: surfaceDustTint,
                    baseVelocity: new Vector2(-vehicle.ForwardSpeed * 0.25f, 0.7f),
                    spreadSpeed: 0.9f,
                    lifetime: 0.38f,
                    startScale: 0.18f,
                    endScale: 0.48f);
            }
        }

        private void EmitLandingDust()
        {
            Vector3 pos = vehicle.ChassisRigidbody != null
                ? vehicle.ChassisRigidbody.transform.position + Vector3.down * 0.7f
                : vehicle.transform.position;
            particlePool.EmitBurst(
                PooledEffectType.TireDust,
                pos,
                baseCount: 6,
                tint: surfaceDustTint,
                baseVelocity: new Vector2(0f, 0.9f),
                spreadSpeed: 2.2f,
                lifetime: 0.50f,
                startScale: 0.25f,
                endScale: 0.72f);
        }

        private void EmitExhaustSmoke(bool accelerating)
        {
            Transform chassis = vehicle.ChassisRigidbody != null ? vehicle.ChassisRigidbody.transform : vehicle.transform;
            Vector2 offset = vehicle.Config != null ? vehicle.Config.ExhaustLocalOffset : new Vector2(-1.4f, -0.1f);
            Vector3 exhaustWorld = chassis.TransformPoint(offset);
            Color smokeColor = accelerating
                ? new Color(0.75f, 0.75f, 0.78f, 0.55f)
                : new Color(0.85f, 0.85f, 0.88f, 0.32f);

            particlePool.EmitBurst(
                PooledEffectType.ExhaustSmoke,
                exhaustWorld,
                baseCount: 1,
                tint: smokeColor,
                baseVelocity: new Vector2(-1.2f, 0.9f),
                spreadSpeed: 0.45f,
                lifetime: 0.52f,
                startScale: 0.16f,
                endScale: 0.55f);
        }
    }
}
