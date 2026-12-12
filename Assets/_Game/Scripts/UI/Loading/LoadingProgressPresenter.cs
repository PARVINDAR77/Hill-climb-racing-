using HillRacing.Configuration;
using HillRacing.Core.Startup;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HillRacing.UI.Loading
{
    public sealed class LoadingProgressPresenter : MonoBehaviour
    {
        private static readonly string[] CachedPercentStrings = BuildPercentCache();

        [SerializeField] private Image progressFillImage;
        [SerializeField] private TMP_Text percentageText;

        private StartupProgressCalculator calculator = new StartupProgressCalculator();
        private float smoothingSpeed = 3.5f;
        private int lastRenderedPercent = -1;

        public float DisplayedProgress => calculator.DisplayedProgress;
        public float TargetProgress => calculator.TargetProgress;
        public int DisplayedPercentage => calculator.GetDisplayedPercentage();
        public bool IsVisuallyComplete => calculator.IsReadyForCompletion && calculator.DisplayedProgress >= 0.999f;

        public void ConfigureForTests(Image fillImage, TMP_Text percentText)
        {
            progressFillImage = fillImage;
            percentageText = percentText;
        }

        public void Initialize(LoadingScreenConfig config)
        {
            if (config != null)
            {
                calculator = new StartupProgressCalculator(
                    config.AppInitWeight,
                    config.ServicesWeight,
                    config.SceneLoadWeight,
                    config.FinalizationWeight);
                smoothingSpeed = config.ProgressSmoothingSpeed;
            }
            else
            {
                calculator = new StartupProgressCalculator();
                smoothingSpeed = 3.5f;
            }

            ResetProgress();
        }

        public void ResetProgress()
        {
            calculator.Reset();
            lastRenderedPercent = -1;
            ApplyVisuals(0f, 0);
        }

        public void ReportStageProgress(
            float appInitFraction,
            float servicesFraction,
            float normalizedSceneFraction,
            float finalizationFraction,
            bool allWorkComplete)
        {
            calculator.UpdateTarget(
                appInitFraction,
                servicesFraction,
                normalizedSceneFraction,
                finalizationFraction,
                allWorkComplete);
        }

        public void Tick(float unscaledDeltaTime)
        {
            float displayed = calculator.StepDisplayedProgress(unscaledDeltaTime, smoothingSpeed);
            int percent = calculator.GetDisplayedPercentage();
            ApplyVisuals(displayed, percent);
        }

        private void ApplyVisuals(float normalizedValue, int percent)
        {
            if (progressFillImage != null)
            {
                if (progressFillImage.type != Image.Type.Filled)
                {
                    progressFillImage.type = Image.Type.Filled;
                    progressFillImage.fillMethod = Image.FillMethod.Horizontal;
                    progressFillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
                }

                progressFillImage.fillAmount = Mathf.Clamp01(normalizedValue);
            }

            if (percentageText != null && percent != lastRenderedPercent)
            {
                lastRenderedPercent = percent;
                int clamped = Mathf.Clamp(percent, 0, 100);
                percentageText.text = CachedPercentStrings[clamped];
            }
        }

        private static string[] BuildPercentCache()
        {
            string[] cache = new string[101];
            for (int i = 0; i <= 100; i++)
            {
                cache[i] = i + "%";
            }

            return cache;
        }
    }
}
