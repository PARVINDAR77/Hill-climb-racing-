using System;
using HillRacing.Physics;
using UnityEngine;

namespace HillRacing.Vehicles
{
    [Serializable]
    public struct SuspensionVisualLink
    {
        public Transform chassisMountAnchor;
        public Transform wheelTransform;
        public Transform strutVisualTransform;
        [Tooltip("Unscaled sprite length in world units (e.g. 256px at 100 PPU = 2.56).")]
        public float spriteRestLength;
        public float strutWidthScale;
    }

    public sealed class VehicleVisualController : MonoBehaviour
    {
        [Header("Suspension Visuals")]
        [SerializeField] private SuspensionVisualLink[] suspensionLinks;

        [Header("Optional Lightweight Driver Head Inertia (Visual Only)")]
        [SerializeField] private Transform driverHeadTransform;
        [SerializeField] [Range(0f, 20f)] private float maxHeadTiltDegrees = 10f;
        [SerializeField] [Range(1f, 20f)] private float headSmoothSpeed = 9f;

        private Rigidbody2D chassisRigidbody;
        private float previousForwardVelocity;
        private float currentHeadTilt;

        public void Initialize(Rigidbody2D chassisBody, VehicleSuspension suspension)
        {
            chassisRigidbody = chassisBody;
            previousForwardVelocity = 0f;
            currentHeadTilt = 0f;

            if (driverHeadTransform != null)
            {
                driverHeadTransform.localRotation = Quaternion.identity;
            }
        }

        private void LateUpdate()
        {
            UpdateSuspensionStruts();
            UpdateDriverHeadVisual();
        }

        private void UpdateSuspensionStruts()
        {
            if (suspensionLinks == null)
            {
                return;
            }

            for (int i = 0; i < suspensionLinks.Length; i++)
            {
                SuspensionVisualLink link = suspensionLinks[i];
                if (link.chassisMountAnchor == null || link.wheelTransform == null || link.strutVisualTransform == null)
                {
                    continue;
                }

                Vector3 start = link.chassisMountAnchor.position;
                Vector3 end = link.wheelTransform.position;
                Vector3 delta = end - start;
                float distance = delta.magnitude;

                if (distance < 0.001f)
                {
                    continue;
                }

                // Strut sprite pivot is at top-center (0.5, 1.0), extending downward along local -Y.
                link.strutVisualTransform.position = start;
                float angleDeg = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg + 90f;
                link.strutVisualTransform.rotation = Quaternion.Euler(0f, 0f, angleDeg);

                float restLen = link.spriteRestLength > 0.01f ? link.spriteRestLength : 2.56f;
                float scaleX = link.strutWidthScale > 0.01f ? link.strutWidthScale : 0.22f;
                float scaleY = Mathf.Clamp(distance / restLen, 0.08f, 1.5f);
                link.strutVisualTransform.localScale = new Vector3(scaleX, scaleY, 1f);
            }
        }

        private void UpdateDriverHeadVisual()
        {
            if (driverHeadTransform == null || chassisRigidbody == null || Time.deltaTime <= 0f)
            {
                return;
            }

            float forwardSpeed = Vector2.Dot(chassisRigidbody.linearVelocity, chassisRigidbody.transform.right);
            float accel = (forwardSpeed - previousForwardVelocity) / Mathf.Max(0.001f, Time.deltaTime);
            previousForwardVelocity = forwardSpeed;

            // Positive forward acceleration leans head slightly backward (+Z); braking leans forward (-Z).
            float targetTilt = Mathf.Clamp(accel * 0.65f, -maxHeadTiltDegrees, maxHeadTiltDegrees);
            currentHeadTilt = Mathf.Lerp(currentHeadTilt, targetTilt, Mathf.Clamp01(headSmoothSpeed * Time.deltaTime));
            driverHeadTransform.localRotation = Quaternion.Euler(0f, 0f, currentHeadTilt);
        }
    }
}
