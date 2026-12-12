using HillRacing.Configuration;
using UnityEngine;
using UnityEngine.UI;

namespace HillRacing.UI.Loading
{
    public sealed class LoadingVehicleAnimator : MonoBehaviour
    {
        [Header("Separated Vehicle Presentation Parts")]
        [SerializeField] private RectTransform shadowRect;
        [SerializeField] private RectTransform frontWheelRect;
        [SerializeField] private RectTransform rearWheelRect;
        [SerializeField] private RectTransform frontSuspensionRect;
        [SerializeField] private RectTransform rearSuspensionRect;
        [SerializeField] private RectTransform vehicleBodyRect;
        [SerializeField] private RectTransform driverBodyRect;
        [SerializeField] private RectTransform driverHeadRect;

        [Header("Decorative Exhaust Puffs (Optional)")]
        [SerializeField] private RectTransform[] exhaustPuffRects;
        [SerializeField] private Image[] exhaustPuffImages;
        [SerializeField] private Vector2 exhaustOrigin = new Vector2(-235f, -38f);
        [SerializeField] private float exhaustCycleSeconds = 1.2f;

        private Vector2 bodyBasePosition;
        private Vector2 driverBodyBasePosition;
        private Vector2 driverHeadBasePosition;
        private Vector3 shadowBaseScale = Vector3.one;
        private Vector3 frontSuspensionBaseScale = Vector3.one;
        private Vector3 rearSuspensionBaseScale = Vector3.one;
        private bool baseCached;

        private float bounceSpeed = 2.6f;
        private float bounceAmplitude = 6.5f;
        private float wheelDegreesPerSecond = 166f;
        private float elapsedTime;
        private bool isAnimating;

        public void Configure(LoadingScreenConfig config)
        {
            CacheBaseTransforms();

            if (config != null)
            {
                bounceSpeed = config.VehicleAnimationSpeed;
                bounceAmplitude = config.VehicleBounceAmplitude;

                float radius = Mathf.Max(1f, config.WheelVisualRadiusPixels);
                float angularRadiansPerSecond = config.GroundScrollSpeed / radius;
                wheelDegreesPerSecond = angularRadiansPerSecond * Mathf.Rad2Deg;
            }
        }

        public void SetAnimating(bool animating)
        {
            CacheBaseTransforms();
            isAnimating = animating;
        }

        private void Awake()
        {
            CacheBaseTransforms();
        }

        private void CacheBaseTransforms()
        {
            if (baseCached)
            {
                return;
            }

            if (vehicleBodyRect != null)
            {
                bodyBasePosition = vehicleBodyRect.anchoredPosition;
            }

            if (driverBodyRect != null)
            {
                driverBodyBasePosition = driverBodyRect.anchoredPosition;
            }

            if (driverHeadRect != null)
            {
                driverHeadBasePosition = driverHeadRect.anchoredPosition;
            }

            if (shadowRect != null)
            {
                shadowBaseScale = shadowRect.localScale;
            }

            if (frontSuspensionRect != null)
            {
                frontSuspensionBaseScale = frontSuspensionRect.localScale;
            }

            if (rearSuspensionRect != null)
            {
                rearSuspensionBaseScale = rearSuspensionRect.localScale;
            }

            baseCached = true;
        }

        private void Update()
        {
            if (!isAnimating)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f)
            {
                return;
            }

            if (dt > 0.1f)
            {
                dt = 0.1f;
            }

            elapsedTime += dt;

            // Rotate wheels clockwise to match rightward apparent travel over leftward scrolling terrain.
            float wheelStepDeg = -wheelDegreesPerSecond * dt;
            if (frontWheelRect != null)
            {
                frontWheelRect.Rotate(0f, 0f, wheelStepDeg);
            }

            if (rearWheelRect != null)
            {
                rearWheelRect.Rotate(0f, 0f, wheelStepDeg);
            }

            float phase = elapsedTime * bounceSpeed * Mathf.PI * 2f * 0.5f;
            float bounceOffset = (Mathf.Sin(phase) * 0.72f + Mathf.Sin(phase * 2.15f + 0.6f) * 0.28f) * bounceAmplitude;
            float pitchDegrees = Mathf.Cos(phase * 0.85f) * 1.4f;

            if (vehicleBodyRect != null)
            {
                vehicleBodyRect.anchoredPosition = new Vector2(bodyBasePosition.x, bodyBasePosition.y + bounceOffset);
                vehicleBodyRect.localRotation = Quaternion.Euler(0f, 0f, pitchDegrees);
            }

            float suspensionStretch = 1f + (bounceOffset / 75f);
            if (frontSuspensionRect != null)
            {
                frontSuspensionRect.localScale = new Vector3(
                    frontSuspensionBaseScale.x,
                    frontSuspensionBaseScale.y * Mathf.Clamp(suspensionStretch + (pitchDegrees * 0.015f), 0.78f, 1.25f),
                    frontSuspensionBaseScale.z);
            }

            if (rearSuspensionRect != null)
            {
                rearSuspensionRect.localScale = new Vector3(
                    rearSuspensionBaseScale.x,
                    rearSuspensionBaseScale.y * Mathf.Clamp(suspensionStretch - (pitchDegrees * 0.015f), 0.78f, 1.25f),
                    rearSuspensionBaseScale.z);
            }

            // Keep driver seated cleanly inside the cab with subtle cohesive bounce (never detaching head from neck).
            float driverOffset = bounceOffset * 0.94f;
            if (driverBodyRect != null)
            {
                driverBodyRect.anchoredPosition = new Vector2(driverBodyBasePosition.x, driverBodyBasePosition.y + driverOffset);
                driverBodyRect.localRotation = Quaternion.Euler(0f, 0f, pitchDegrees * 0.9f);
            }

            if (driverHeadRect != null)
            {
                float headBob = driverOffset + (Mathf.Sin(phase - 0.35f) * Mathf.Min(1.6f, bounceAmplitude * 0.22f));
                float headTilt = pitchDegrees + (Mathf.Cos(phase - 0.55f) * 2.4f);
                driverHeadRect.anchoredPosition = new Vector2(driverHeadBasePosition.x, driverHeadBasePosition.y + headBob);
                driverHeadRect.localRotation = Quaternion.Euler(0f, 0f, headTilt);
            }

            if (shadowRect != null)
            {
                float shadowScaleX = 1f - (bounceOffset * 0.008f);
                shadowRect.localScale = new Vector3(
                    shadowBaseScale.x * Mathf.Clamp(shadowScaleX, 0.9f, 1.08f),
                    shadowBaseScale.y,
                    shadowBaseScale.z);
            }

            TickExhaustPuffs();
        }

        private void TickExhaustPuffs()
        {
            if (exhaustPuffRects == null || exhaustPuffRects.Length == 0 || exhaustCycleSeconds <= 0.05f)
            {
                return;
            }

            int count = exhaustPuffRects.Length;
            for (int i = 0; i < count; i++)
            {
                RectTransform puff = exhaustPuffRects[i];
                if (puff == null)
                {
                    continue;
                }

                float phaseOffset = (float)i / count;
                float t = ((elapsedTime / exhaustCycleSeconds) + phaseOffset) % 1f;

                float driftX = -t * 115f;
                float driftY = (t * 42f) + (Mathf.Sin(t * Mathf.PI * 2f) * 5f);
                puff.anchoredPosition = new Vector2(exhaustOrigin.x + driftX, exhaustOrigin.y + driftY);

                float scale = Mathf.Lerp(0.32f, 1.05f, t);
                puff.localScale = new Vector3(scale, scale, 1f);

                if (exhaustPuffImages != null && i < exhaustPuffImages.Length && exhaustPuffImages[i] != null)
                {
                    float alpha = t < 0.2f ? (t / 0.2f) * 0.72f : (1f - ((t - 0.2f) / 0.8f)) * 0.72f;
                    Color c = exhaustPuffImages[i].color;
                    c.a = Mathf.Clamp01(alpha);
                    exhaustPuffImages[i].color = c;
                }
            }
        }
    }
}
