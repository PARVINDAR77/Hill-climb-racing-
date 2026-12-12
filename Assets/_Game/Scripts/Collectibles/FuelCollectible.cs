using System;
using HillRacing.Vehicles;
using UnityEngine;

namespace HillRacing.Collectibles
{
    public sealed class FuelCollectible : CollectibleBase
    {
        [Header("Fuel Refill")]
        [SerializeField] [Range(10f, 100f)] private float refillAmount = 100f;
        [SerializeField] [Range(0f, 15f)] private float pulseSpeed = 3.6f;

        public float RefillAmount => refillAmount;

        public event Action<FuelCollectible, float, Vector3> FuelCollected;

        public void ConfigureFuel(float amount)
        {
            refillAmount = Mathf.Clamp(amount, 10f, 100f);
        }

        public override void ResetForPool()
        {
            FuelCollected = null;
            base.ResetForPool();
        }

        protected override void OnCollected(VehicleController collector)
        {
            FuelCollected?.Invoke(this, refillAmount, transform.position);
        }

        protected override void Update()
        {
            base.Update();

            if (!isCollected && !isPlayingCollectAnim && pulseSpeed > 0.01f)
            {
                float pulse = 1.0f + (0.06f * Mathf.Sin((Time.time * pulseSpeed) + animPhase));
                transform.localScale = baseScale * pulse;
            }
        }
    }
}
