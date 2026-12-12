using System;
using UnityEngine;

namespace HillRacing.Vehicles
{
    /// <summary>
    /// Lightweight spring-damped cartoon driver motion and head-impact detection.
    /// Avoids unstable ragdoll jitters during normal bumpy driving while delivering crisp
    /// visual acceleration/braking/landing feedback and reliable head-impact crash events.
    /// </summary>
    public sealed class DriverController : MonoBehaviour
    {
        [Header("Driver Visual Parts")]
        [SerializeField] private Transform torsoTransform;
        [SerializeField] private Transform headTransform;
        [SerializeField] private Transform headImpactOrigin;

        [Header("Spring-Damped Motion Tuning")]
        [SerializeField] [Range(4f, 35f)] private float maxHeadTiltDegrees = 22f;
        [SerializeField] [Range(2f, 20f)] private float maxTorsoTiltDegrees = 12f;
        [SerializeField] [Range(2f, 30f)] private float springStiffness = 18f;
        [SerializeField] [Range(0.2f, 1.5f)] private float springDamping = 0.72f;
        [SerializeField] [Range(0f, 0.2f)] private float landingBobAmplitude = 0.08f;

        [Header("Head Impact Detection")]
        [SerializeField] [Range(0.15f, 0.6f)] private float headSensorRadius = 0.28f;
        [SerializeField] private LayerMask groundLayerMask = 1 << 6;
        [SerializeField] [Min(0.5f)] private float fatalHeadImpactSpeed = 2.6f;

        private Rigidbody2D chassisRigidbody;
        private Vector2 previousVelocity;
        private Vector3 headBaseLocalPos;
        private Vector3 torsoBaseLocalPos;
        private float headAngle;
        private float headAngularVelocity;
        private float torsoAngle;
        private float headBobOffset;
        private bool isCrashedVisual;
        private bool initialized;

        public Transform HeadTransform => headTransform;
        public Transform TorsoTransform => torsoTransform;
        public Vector3 HeadWorldPosition => headImpactOrigin != null
            ? headImpactOrigin.position
            : (headTransform != null ? headTransform.position : transform.position + Vector3.up * 0.7f);
        public float HeadSensorRadius => headSensorRadius;
        public float FatalHeadImpactSpeed => fatalHeadImpactSpeed;
        public bool IsCrashedVisual => isCrashedVisual;

        public event Action<float, Vector3> SignificantHeadImpact;

        public void Initialize(Rigidbody2D chassisBody, LayerMask groundMask)
        {
            chassisRigidbody = chassisBody;
            if (groundMask.value != 0)
            {
                groundLayerMask = groundMask;
            }

            AutoDiscoverPartsIfNeeded();

            if (headTransform != null)
            {
                headBaseLocalPos = headTransform.localPosition;
            }

            if (torsoTransform != null)
            {
                torsoBaseLocalPos = torsoTransform.localPosition;
            }

            ResetDriverState();
            initialized = true;
        }

        public void ResetDriverState()
        {
            previousVelocity = chassisRigidbody != null ? chassisRigidbody.linearVelocity : Vector2.zero;
            headAngle = 0f;
            headAngularVelocity = 0f;
            torsoAngle = 0f;
            headBobOffset = 0f;
            isCrashedVisual = false;

            if (headTransform != null)
            {
                headTransform.localRotation = Quaternion.identity;
                if (initialized)
                {
                    headTransform.localPosition = headBaseLocalPos;
                }
            }

            if (torsoTransform != null)
            {
                torsoTransform.localRotation = Quaternion.identity;
                if (initialized)
                {
                    torsoTransform.localPosition = torsoBaseLocalPos;
                }
            }
        }

        public void TriggerCrashPose()
        {
            isCrashedVisual = true;
            if (headTransform != null)
            {
                headTransform.localRotation = Quaternion.Euler(0f, 0f, -48f);
            }

            if (torsoTransform != null)
            {
                torsoTransform.localRotation = Quaternion.Euler(0f, 0f, -22f);
            }
        }

        public bool CheckHeadGroundContact(out float impactSpeed)
        {
            impactSpeed = 0f;
            if (chassisRigidbody == null)
            {
                return false;
            }

            Vector2 headPos = HeadWorldPosition;
            Collider2D hit = Physics2D.OverlapCircle(headPos, headSensorRadius, groundLayerMask);
            if (hit == null)
            {
                return false;
            }

            // Compute actual point velocity at the driver's head (linear + angular contribution).
            Vector2 pointVel = chassisRigidbody.GetPointVelocity(headPos);
            impactSpeed = pointVel.magnitude;
            return true;
        }

        private void FixedUpdate()
        {
            if (!initialized || isCrashedVisual || chassisRigidbody == null)
            {
                return;
            }

            if (CheckHeadGroundContact(out float impactSpeed))
            {
                // Require either meaningful impact velocity OR inverted orientation pressing head into ground.
                float upDot = Vector2.Dot(chassisRigidbody.transform.up, Vector2.up);
                if (impactSpeed >= fatalHeadImpactSpeed || upDot < 0.05f)
                {
                    SignificantHeadImpact?.Invoke(impactSpeed, HeadWorldPosition);
                }
            }
        }

        private void LateUpdate()
        {
            if (!initialized || isCrashedVisual || chassisRigidbody == null || Time.deltaTime <= 0f)
            {
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Vector2 currentVel = chassisRigidbody.linearVelocity;
            Vector2 accelWorld = (currentVel - previousVelocity) / Mathf.Max(0.001f, dt);
            previousVelocity = currentVel;

            float localForwardAccel = Vector2.Dot(accelWorld, chassisRigidbody.transform.right);
            float localVerticalAccel = Vector2.Dot(accelWorld, chassisRigidbody.transform.up);

            // Second-order damped spring for lively cartoon head nod without physics instability.
            float targetHeadAngle = Mathf.Clamp(localForwardAccel * 1.15f, -maxHeadTiltDegrees, maxHeadTiltDegrees);
            float springForce = (targetHeadAngle - headAngle) * springStiffness;
            float dampingForce = -headAngularVelocity * (2f * Mathf.Sqrt(springStiffness) * springDamping);
            headAngularVelocity += (springForce + dampingForce) * dt;
            headAngle = Mathf.Clamp(headAngle + (headAngularVelocity * dt), -maxHeadTiltDegrees * 1.25f, maxHeadTiltDegrees * 1.25f);

            float targetTorsoAngle = Mathf.Clamp(localForwardAccel * 0.55f, -maxTorsoTiltDegrees, maxTorsoTiltDegrees);
            torsoAngle = Mathf.Lerp(torsoAngle, targetTorsoAngle, Mathf.Clamp01(9f * dt));

            float targetBob = Mathf.Clamp(-localVerticalAccel * 0.004f, -landingBobAmplitude, landingBobAmplitude);
            headBobOffset = Mathf.Lerp(headBobOffset, targetBob, Mathf.Clamp01(12f * dt));

            if (torsoTransform != null)
            {
                torsoTransform.localRotation = Quaternion.Euler(0f, 0f, torsoAngle);
                torsoTransform.localPosition = torsoBaseLocalPos + new Vector3(0f, headBobOffset * 0.45f, 0f);
            }

            if (headTransform != null)
            {
                headTransform.localRotation = Quaternion.Euler(0f, 0f, headAngle);
                headTransform.localPosition = headBaseLocalPos + new Vector3(0f, headBobOffset, 0f);
            }
        }

        private void AutoDiscoverPartsIfNeeded()
        {
            if (torsoTransform == null || headTransform == null)
            {
                Transform[] children = GetComponentsInChildren<Transform>(includeInactive: true);
                for (int i = 0; i < children.Length; i++)
                {
                    Transform child = children[i];
                    if (headTransform == null && child.name.IndexOf("DriverHead", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        headTransform = child;
                    }
                    else if (torsoTransform == null && child.name.IndexOf("DriverBody", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        torsoTransform = child;
                    }
                }
            }

            if (headImpactOrigin == null)
            {
                headImpactOrigin = headTransform;
            }
        }
    }
}
