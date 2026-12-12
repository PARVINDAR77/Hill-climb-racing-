using UnityEngine;

namespace HillRacing.Camera
{
    /// <summary>
    /// Temporary Phase 3 development camera for testing vehicle physics.
    /// Full dynamic Cinemachine camera and parallax system will be implemented in Phase 5.
    /// </summary>
    public sealed class DevelopmentFollowCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 followOffset = new Vector3(2.8f, 1.2f, -10f);
        [SerializeField] [Range(0.02f, 0.5f)] private float smoothTime = 0.14f;

        private Vector3 smoothVelocity;

        public Transform Target => target;

        public void SetTarget(Transform newTarget, bool snapImmediately)
        {
            target = newTarget;
            smoothVelocity = Vector3.zero;

            if (snapImmediately && target != null)
            {
                Vector3 snapped = target.position + followOffset;
                snapped.z = followOffset.z;
                transform.position = snapped;
                transform.rotation = Quaternion.identity;
            }
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            Vector3 desired = target.position + followOffset;
            desired.z = followOffset.z;

            transform.position = Vector3.SmoothDamp(
                transform.position,
                desired,
                ref smoothVelocity,
                smoothTime);

            // Never rotate the camera with the vehicle.
            transform.rotation = Quaternion.identity;
        }
    }
}
