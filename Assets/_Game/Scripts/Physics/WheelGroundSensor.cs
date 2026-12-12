using UnityEngine;

namespace HillRacing.Physics
{
    public enum WheelRole
    {
        Front = 0,
        Rear = 1,
        Mid = 2
    }

    public sealed class WheelGroundSensor : MonoBehaviour
    {
        private const int MaxContacts = 8;

        [SerializeField] private WheelRole wheelRole = WheelRole.Rear;
        [SerializeField] private Rigidbody2D wheelRigidbody;
        [SerializeField] private LayerMask groundLayerMask = 1 << 6;
        [SerializeField] [Range(0f, 0.25f)] private float groundedGracePeriod = 0.08f;
        [SerializeField] [Range(-1f, 0.9f)] private float minGroundNormalY = 0.15f;

        private readonly ContactPoint2D[] contactBuffer = new ContactPoint2D[MaxContacts];
        private float graceTimer;

        public WheelRole Role => wheelRole;
        public bool IsRawGrounded { get; private set; }
        public bool IsGrounded => IsRawGrounded || graceTimer > 0f;
        public int ContactCount { get; private set; }
        public Vector2 GroundNormal { get; private set; } = Vector2.up;
        public Vector2 LastContactPoint { get; private set; }
        public Collider2D ContactSurface { get; private set; }

        public void Configure(
            WheelRole role,
            Rigidbody2D body,
            LayerMask mask,
            float gracePeriod,
            float minNormalY)
        {
            wheelRole = role;
            wheelRigidbody = body;
            groundLayerMask = mask;
            groundedGracePeriod = Mathf.Max(0f, gracePeriod);
            minGroundNormalY = minNormalY;
        }

        private void Awake()
        {
            if (wheelRigidbody == null)
            {
                wheelRigidbody = GetComponentInParent<Rigidbody2D>();
            }
        }

        public void SampleContacts(float fixedDeltaTime)
        {
            if (wheelRigidbody == null)
            {
                ClearState();
                return;
            }

            int rawCount = wheelRigidbody.GetContacts(contactBuffer);
            int validContacts = 0;
            Vector2 normalSum = Vector2.zero;
            Vector2 pointSum = Vector2.zero;
            Collider2D firstSurface = null;

            for (int i = 0; i < rawCount; i++)
            {
                ContactPoint2D contact = contactBuffer[i];
                Collider2D other = contact.collider;
                if (other == null || other.isTrigger)
                {
                    continue;
                }

                int otherLayerBit = 1 << other.gameObject.layer;
                if ((groundLayerMask.value & otherLayerBit) == 0)
                {
                    continue;
                }

                if (contact.normal.y < minGroundNormalY)
                {
                    continue;
                }

                validContacts++;
                normalSum += contact.normal;
                pointSum += contact.point;
                if (firstSurface == null)
                {
                    firstSurface = other;
                }
            }

            ContactCount = validContacts;
            if (validContacts > 0)
            {
                IsRawGrounded = true;
                graceTimer = groundedGracePeriod;
                GroundNormal = (normalSum / validContacts).normalized;
                LastContactPoint = pointSum / validContacts;
                ContactSurface = firstSurface;
            }
            else
            {
                IsRawGrounded = false;
                if (graceTimer > 0f)
                {
                    graceTimer = Mathf.Max(0f, graceTimer - fixedDeltaTime);
                }

                if (graceTimer <= 0f)
                {
                    GroundNormal = Vector2.up;
                    ContactSurface = null;
                }
            }
        }

        public void ClearState()
        {
            IsRawGrounded = false;
            graceTimer = 0f;
            ContactCount = 0;
            GroundNormal = Vector2.up;
            LastContactPoint = transform.position;
            ContactSurface = null;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = IsGrounded ? Color.green : Color.red;
            Gizmos.DrawWireSphere(transform.position, 0.1f);

            if (IsGrounded)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawLine(LastContactPoint, LastContactPoint + (GroundNormal * 0.65f));
            }
        }
    }
}
