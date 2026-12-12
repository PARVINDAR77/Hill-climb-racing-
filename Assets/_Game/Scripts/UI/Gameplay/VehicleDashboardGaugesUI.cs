using HillRacing.Gameplay;
using HillRacing.Vehicles;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HillRacing.UI.Gameplay
{
    /// <summary>
    /// Authentic Hill Climb Racing dual analog chrome dashboard cluster (RPM + SPEED KM/H)
    /// positioned cleanly at bottom-center between the Brake and Gas pedals.
    /// Zero per-frame allocations; dead-center-pivot needles accurately reflect live RPM & KM/H.
    /// </summary>
    public sealed class VehicleDashboardGaugesUI : MonoBehaviour
    {
        [Header("Data Source")]
        [SerializeField] private GameplayController gameplayController;

        [Header("Analog Gauge Needles")]
        [SerializeField] private RectTransform rpmNeedle;
        [SerializeField] private RectTransform boostNeedle;
        [SerializeField] private TMP_Text speedReadoutText;

        [Header("Needle Sweep Calibration (Z Degrees)")]
        [SerializeField] private float minNeedleAngleDegrees = 130f;
        [SerializeField] private float maxNeedleAngleDegrees = -130f;
        [SerializeField] private float maxSpeedometerKmh = 100f;
        [SerializeField] [Range(2f, 24f)] private float rpmSmoothing = 14f;
        [SerializeField] [Range(2f, 24f)] private float boostSmoothing = 11f;

        private float displayedRpm01;
        private float displayedSpeed01;
        private int lastDisplayedKmh = -1;
        private bool layoutPolished;

        public void Bind(GameplayController controller)
        {
            gameplayController = controller;
        }

        private void Awake()
        {
            EnsureClusterLayoutPolish();
        }

        private void OnEnable()
        {
            EnsureClusterLayoutPolish();
            displayedRpm01 = 0.08f;
            displayedSpeed01 = 0f;
            lastDisplayedKmh = -1;
            ApplyNeedleAngles(displayedRpm01, displayedSpeed01);
        }

        private void Update()
        {
            VehicleController vehicle = gameplayController != null ? gameplayController.ActiveVehicle : null;
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            float targetRpm01 = 0.06f;
            float targetSpeed01 = 0f;
            float speedKmh = 0f;

            if (vehicle != null && vehicle.IsInitialized)
            {
                float maxMotor = vehicle.RuntimeStats.MaxMotorSpeed > 10f
                    ? vehicle.RuntimeStats.MaxMotorSpeed
                    : (vehicle.Config != null ? Mathf.Max(100f, vehicle.Config.MaxMotorSpeed) : 1850f);

                float speedMs = Mathf.Abs(vehicle.ForwardSpeed);
                speedKmh = speedMs * 3.6f;
                targetSpeed01 = Mathf.Clamp01(speedKmh / Mathf.Max(40f, maxSpeedometerKmh));

                bool hasFuel = vehicle.HasFuel;
                float throttle = hasFuel && vehicle.CurrentInput.HasThrottle ? vehicle.CurrentInput.Throttle : 0f;
                float brake = vehicle.CurrentInput.HasBrake ? vehicle.CurrentInput.Brake : 0f;
                float motorNorm = vehicle.MotorController != null
                    ? Mathf.Clamp01(Mathf.Abs(vehicle.MotorController.CommandedMotorSpeed) / maxMotor)
                    : targetSpeed01;

                if (!hasFuel)
                {
                    targetRpm01 = 0.02f;
                }
                else
                {
                    float idlePulse = 0.09f + (Mathf.Sin(Time.time * 18f) * 0.014f);
                    float rawRpm = Mathf.Clamp01(idlePulse + (throttle * 0.54f) + (motorNorm * 0.40f) + (brake * 0.08f));
                    if (rawRpm > 0.88f && throttle > 0.1f)
                    {
                        rawRpm = Mathf.Clamp01(rawRpm + (Mathf.Sin(Time.time * 54f) * 0.028f));
                    }

                    targetRpm01 = rawRpm;
                }
            }

            float rpmT = 1f - Mathf.Exp(-rpmSmoothing * dt);
            float spdT = 1f - Mathf.Exp(-boostSmoothing * dt);
            displayedRpm01 = Mathf.Lerp(displayedRpm01, targetRpm01, rpmT);
            displayedSpeed01 = Mathf.Lerp(displayedSpeed01, targetSpeed01, spdT);

            ApplyNeedleAngles(displayedRpm01, displayedSpeed01);

            if (speedReadoutText != null)
            {
                int roundedKmh = Mathf.Clamp(Mathf.RoundToInt(speedKmh), 0, 999);
                if (roundedKmh != lastDisplayedKmh)
                {
                    lastDisplayedKmh = roundedKmh;
                    speedReadoutText.text = $"{roundedKmh} KM/H";
                }
            }
        }

        private void ApplyNeedleAngles(float rpm01, float speed01)
        {
            if (rpmNeedle != null)
            {
                float angle = Mathf.Lerp(minNeedleAngleDegrees, maxNeedleAngleDegrees, Mathf.Clamp01(rpm01));
                rpmNeedle.localRotation = Quaternion.Euler(0f, 0f, angle);
            }

            if (boostNeedle != null)
            {
                float angle = Mathf.Lerp(minNeedleAngleDegrees, maxNeedleAngleDegrees, Mathf.Clamp01(speed01));
                boostNeedle.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        /// <summary>
        /// Ensures dead-center needle pivots (matching the centered hub on SPR_UI_Gauge_Needle),
        /// clean spacing off the bottom edge, and a sleek integrated brushed-metal LED speed pod.
        /// </summary>
        private void EnsureClusterLayoutPolish()
        {
            if (layoutPolished)
            {
                return;
            }

            layoutPolished = true;

            RectTransform rootRt = transform as RectTransform;
            if (rootRt != null)
            {
                // Lift cluster cleanly off bottom bezel so dials + glossy KM/H badge float cleanly on all aspect ratios
                rootRt.anchoredPosition = new Vector2(0f, 134f);
                rootRt.sizeDelta = new Vector2(440f, 224f);
            }

            ConfigureDialAndNeedle(rpmNeedle, new Vector2(-108f, 14f), 188f);
            ConfigureDialAndNeedle(boostNeedle, new Vector2(108f, 14f), 188f);

            if (speedReadoutText != null)
            {
                RectTransform pillRt = speedReadoutText.transform.parent as RectTransform;
                if (pillRt != null && pillRt != rootRt)
                {
                    pillRt.anchorMin = new Vector2(0.5f, 0.5f);
                    pillRt.anchorMax = new Vector2(0.5f, 0.5f);
                    pillRt.anchoredPosition = new Vector2(0f, -84f);
                    pillRt.sizeDelta = new Vector2(168f, 56f);

                    Image pillImg = pillRt.GetComponent<Image>();
                    if (pillImg != null)
                    {
                        // Preserve full brightness of glossy silver-cyan SPR_UI_Panel_Card bezel (never tint near-black!)
                        pillImg.color = Color.white;
                        pillImg.raycastTarget = false;
                    }
                }

                speedReadoutText.color = new Color(0.48f, 0.96f, 1.0f, 1f);
                speedReadoutText.fontSize = 26f;
                speedReadoutText.fontStyle = FontStyles.Bold;
                speedReadoutText.alignment = TextAlignmentOptions.Center;
                speedReadoutText.horizontalAlignment = HorizontalAlignmentOptions.Center;
                speedReadoutText.verticalAlignment = VerticalAlignmentOptions.Middle;
            }
        }

        private static void ConfigureDialAndNeedle(RectTransform needle, Vector2 dialPos, float dialDiameter)
        {
            if (needle == null)
            {
                return;
            }

            RectTransform dialRt = needle.parent as RectTransform;
            if (dialRt != null)
            {
                dialRt.anchorMin = new Vector2(0.5f, 0.5f);
                dialRt.anchorMax = new Vector2(0.5f, 0.5f);
                dialRt.anchoredPosition = dialPos;
                dialRt.sizeDelta = new Vector2(dialDiameter, dialDiameter);
            }

            // Dead-center pivot matches the centered hub cap in SPR_UI_Gauge_Needle.png!
            needle.anchorMin = new Vector2(0.5f, 0.5f);
            needle.anchorMax = new Vector2(0.5f, 0.5f);
            needle.pivot = new Vector2(0.5f, 0.5f);
            needle.anchoredPosition = Vector2.zero;
            needle.sizeDelta = new Vector2(dialDiameter * 0.25f, dialDiameter * 0.96f);
        }
    }
}
