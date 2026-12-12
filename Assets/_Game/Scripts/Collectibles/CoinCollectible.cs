using System;
using HillRacing.Vehicles;
using UnityEngine;

namespace HillRacing.Collectibles
{
    public sealed class CoinCollectible : CollectibleBase
    {
        [Header("Coin Value")]
        [SerializeField] [Min(1)] private int coinValue = 5;
        [SerializeField] [Range(0f, 10f)] private float shimmerScaleSpeed = 4.5f;

        private float tierScaleMultiplier = 1f;

        public int CoinValue => coinValue;

        public event Action<CoinCollectible, int, Vector3> CoinCollected;

        public void ConfigureCoin(int value, Sprite overrideSprite = null)
        {
            coinValue = Mathf.Max(1, value);
            tierScaleMultiplier = coinValue >= 100 ? 1.08f : (coinValue >= 50 ? 1.05f : (coinValue >= 15 ? 1.02f : 1.0f));
            if (spriteRenderer != null && overrideSprite != null)
            {
                spriteRenderer.sprite = overrideSprite;
            }
        }

        public override void ActivateAt(Vector3 worldPos, int chunkIndex, float phaseOffset)
        {
            base.ActivateAt(worldPos, chunkIndex, phaseOffset);
            transform.localScale = baseScale * tierScaleMultiplier;
        }

        public override void ResetForPool()
        {
            CoinCollected = null;
            tierScaleMultiplier = 1f;
            base.ResetForPool();
        }

        protected override void OnCollected(VehicleController collector)
        {
            CoinCollected?.Invoke(this, coinValue, transform.position);
        }

        protected override void Update()
        {
            base.Update();

            if (!isCollected && !isPlayingCollectAnim && shimmerScaleSpeed > 0.01f)
            {
                // Subtle horizontal coin spin shimmer without distorting physics collider bounds.
                float spinWidth = 0.84f + (0.16f * Mathf.Abs(Mathf.Cos((Time.time * shimmerScaleSpeed) + animPhase)));
                transform.localScale = new Vector3(
                    baseScale.x * tierScaleMultiplier * spinWidth,
                    baseScale.y * tierScaleMultiplier,
                    baseScale.z);
            }
        }
    }
}
