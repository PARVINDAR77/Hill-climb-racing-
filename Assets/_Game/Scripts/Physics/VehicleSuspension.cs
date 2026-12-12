using System;
using HillRacing.Configuration;
using UnityEngine;

namespace HillRacing.Physics
{
    [Serializable]
    public struct WheelSuspensionSlot
    {
        public WheelRole role;
        public WheelJoint2D wheelJoint;
        public Rigidbody2D wheelRigidbody;
        public CircleCollider2D wheelCollider;
        public Transform chassisMountPoint;
        public Vector2 restLocalAnchor;
    }

    public sealed class VehicleSuspension : MonoBehaviour
    {
        [SerializeField] private WheelSuspensionSlot[] wheelSlots;

        private float frequencyMultiplier = 1f;
        private float dampingMultiplier = 1f;
        private float tireFrictionMultiplier = 1f;
        private PhysicsMaterial2D runtimeTireMaterial;
        private VehicleConfig appliedConfig;

        public WheelSuspensionSlot[] WheelSlots => wheelSlots;
        public int WheelCount => wheelSlots != null ? wheelSlots.Length : 0;

        public void ConfigureSlots(WheelSuspensionSlot[] slots)
        {
            wheelSlots = slots;
        }

        public void ApplyConfig(VehicleConfig config)
        {
            if (config == null || wheelSlots == null)
            {
                return;
            }

            appliedConfig = config;

            for (int i = 0; i < wheelSlots.Length; i++)
            {
                WheelSuspensionSlot slot = wheelSlots[i];
                bool isFront = slot.role == WheelRole.Front;

                if (slot.wheelRigidbody != null)
                {
                    slot.wheelRigidbody.bodyType = RigidbodyType2D.Dynamic;
                    slot.wheelRigidbody.simulated = true;
                    slot.wheelRigidbody.mass = isFront ? config.FrontWheelMass : config.RearWheelMass;
                    slot.wheelRigidbody.gravityScale = config.GravityScale;
                    slot.wheelRigidbody.linearDamping = config.WheelLinearDamping;
                    slot.wheelRigidbody.angularDamping = config.WheelAngularDamping;
                    slot.wheelRigidbody.interpolation = RigidbodyInterpolation2D.Interpolate;
                    slot.wheelRigidbody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                }

                if (slot.wheelCollider != null)
                {
                    slot.wheelCollider.radius = isFront ? config.FrontWheelRadius : config.RearWheelRadius;
                    if (config.TireMaterial != null)
                    {
                        slot.wheelCollider.sharedMaterial = ResolveTireMaterial(config.TireMaterial);
                    }
                }

                if (slot.wheelJoint != null)
                {
                    if (slot.wheelRigidbody != null)
                    {
                        slot.wheelJoint.connectedBody = slot.wheelRigidbody;
                    }

                    slot.wheelJoint.enableCollision = false;
                    slot.wheelJoint.autoConfigureConnectedAnchor = false;
                    slot.wheelJoint.connectedAnchor = Vector2.zero;

                    Vector2 targetAnchor = slot.restLocalAnchor != Vector2.zero
                        ? slot.restLocalAnchor
                        : (isFront ? config.FrontWheelAnchorOffset : config.RearWheelAnchorOffset);
                    slot.wheelJoint.anchor = targetAnchor;

                    JointSuspension2D suspension = slot.wheelJoint.suspension;
                    float baseFreq = isFront ? config.FrontSuspensionFrequency : config.RearSuspensionFrequency;
                    float baseDamp = isFront ? config.FrontDampingRatio : config.RearDampingRatio;
                    suspension.frequency = Mathf.Clamp(baseFreq * frequencyMultiplier, 1f, 20f);
                    suspension.dampingRatio = Mathf.Clamp(baseDamp * dampingMultiplier, 0.1f, 1.5f);
                    suspension.angle = config.SuspensionAngle;
                    slot.wheelJoint.suspension = suspension;
                }
            }
        }

        public void ApplyUpgradeMultipliers(float newFrequencyMultiplier, float newDampingMultiplier)
        {
            frequencyMultiplier = Mathf.Clamp(newFrequencyMultiplier, 0.5f, 2.5f);
            dampingMultiplier = Mathf.Clamp(newDampingMultiplier, 0.5f, 2.0f);
            if (appliedConfig != null)
            {
                ApplyConfig(appliedConfig);
            }
        }

        public void ApplyTireFrictionMultiplier(float newFrictionMultiplier)
        {
            tireFrictionMultiplier = Mathf.Clamp(newFrictionMultiplier, 0.6f, 2.0f);
            if (appliedConfig != null)
            {
                ApplyConfig(appliedConfig);
            }
        }

        private PhysicsMaterial2D ResolveTireMaterial(PhysicsMaterial2D baseMaterial)
        {
            if (baseMaterial == null || Mathf.Approximately(tireFrictionMultiplier, 1f))
            {
                return baseMaterial;
            }

            if (runtimeTireMaterial == null)
            {
                runtimeTireMaterial = new PhysicsMaterial2D("RuntimeUpgradedTireMaterial");
            }

            runtimeTireMaterial.friction = Mathf.Clamp(baseMaterial.friction * tireFrictionMultiplier, 0.2f, 2.2f);
            runtimeTireMaterial.bounciness = baseMaterial.bounciness;
            return runtimeTireMaterial;
        }

        private void OnDestroy()
        {
            if (runtimeTireMaterial != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(runtimeTireMaterial);
                }
                else
                {
                    DestroyImmediate(runtimeTireMaterial);
                }

                runtimeTireMaterial = null;
            }
        }

        public float GetSuspensionDisplacement(WheelRole role)
        {
            if (wheelSlots == null)
            {
                return 0f;
            }

            for (int i = 0; i < wheelSlots.Length; i++)
            {
                WheelSuspensionSlot slot = wheelSlots[i];
                if (slot.role == role && slot.wheelJoint != null)
                {
                    return slot.wheelJoint.jointTranslation;
                }
            }

            return 0f;
        }
    }
}
