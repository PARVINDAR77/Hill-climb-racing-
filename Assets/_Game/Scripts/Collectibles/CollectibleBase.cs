using System;
using HillRacing.Vehicles;
using UnityEngine;

namespace HillRacing.Collectibles
{
    [RequireComponent(typeof(CircleCollider2D))]
    public abstract class CollectibleBase : MonoBehaviour
    {
        [Header("Visual & Animation")]
        [SerializeField] protected SpriteRenderer spriteRenderer;
        [SerializeField] protected CircleCollider2D triggerCollider;
        [SerializeField] [Range(0f, 0.35f)] protected float bobAmplitude = 0.08f;
        [SerializeField] [Range(0.5f, 8f)] protected float bobSpeed = 3.2f;
        [SerializeField] [Range(0.08f, 0.45f)] protected float collectAnimDuration = 0.22f;

        protected Vector3 basePosition;
        protected Vector3 baseScale = Vector3.one;
        protected float animPhase;
        protected bool isCollected;
        protected bool isPlayingCollectAnim;
        protected float collectAnimElapsed;

        public bool IsCollected => isCollected;
        public bool IsActiveCollectible => gameObject.activeSelf && !isCollected;
        public int SpawnChunkIndex { get; private set; } = int.MinValue;

        public event Action<CollectibleBase> CollectionAnimationCompleted;

        protected virtual void Awake()
        {
            if (triggerCollider == null)
            {
                triggerCollider = GetComponent<CircleCollider2D>();
            }

            if (triggerCollider != null)
            {
                triggerCollider.isTrigger = true;
            }

            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            baseScale = transform.localScale;
        }

        public virtual void ActivateAt(Vector3 worldPos, int chunkIndex, float phaseOffset)
        {
            SpawnChunkIndex = chunkIndex;
            basePosition = new Vector3(worldPos.x, worldPos.y, -0.02f);
            animPhase = phaseOffset;
            isCollected = false;
            isPlayingCollectAnim = false;
            collectAnimElapsed = 0f;

            transform.position = basePosition;
            transform.localScale = baseScale;
            transform.localRotation = Quaternion.identity;

            if (spriteRenderer != null)
            {
                spriteRenderer.color = Color.white;
            }

            if (triggerCollider != null)
            {
                triggerCollider.enabled = true;
                triggerCollider.isTrigger = true;
            }

            gameObject.SetActive(true);
        }

        public virtual void ResetForPool()
        {
            isCollected = false;
            isPlayingCollectAnim = false;
            collectAnimElapsed = 0f;
            SpawnChunkIndex = int.MinValue;

            if (triggerCollider != null)
            {
                triggerCollider.enabled = false;
            }

            gameObject.SetActive(false);
        }

        public bool TryCollect(VehicleController collector)
        {
            if (isCollected || collector == null)
            {
                return false;
            }

            isCollected = true;
            isPlayingCollectAnim = true;
            collectAnimElapsed = 0f;

            if (triggerCollider != null)
            {
                triggerCollider.enabled = false;
            }

            OnCollected(collector);
            return true;
        }

        protected abstract void OnCollected(VehicleController collector);

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (isCollected || other == null)
            {
                return;
            }

            VehicleController vehicle = other.GetComponentInParent<VehicleController>();
            if (vehicle != null)
            {
                TryCollect(vehicle);
            }
        }

        protected virtual void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            if (isPlayingCollectAnim)
            {
                collectAnimElapsed += dt;
                float t = Mathf.Clamp01(collectAnimElapsed / Mathf.Max(0.05f, collectAnimDuration));
                transform.position = basePosition + Vector3.up * (0.75f * t);
                transform.localScale = baseScale * Mathf.Lerp(1.0f, 1.45f, t);
                if (spriteRenderer != null)
                {
                    Color c = spriteRenderer.color;
                    c.a = 1f - t;
                    spriteRenderer.color = c;
                }

                if (t >= 1f)
                {
                    isPlayingCollectAnim = false;
                    gameObject.SetActive(false);
                    CollectionAnimationCompleted?.Invoke(this);
                }

                return;
            }

            if (!isCollected && bobAmplitude > 0.001f)
            {
                float yOffset = Mathf.Sin((Time.time * bobSpeed) + animPhase) * bobAmplitude;
                transform.position = new Vector3(basePosition.x, basePosition.y + yOffset, basePosition.z);
            }
        }
    }
}
