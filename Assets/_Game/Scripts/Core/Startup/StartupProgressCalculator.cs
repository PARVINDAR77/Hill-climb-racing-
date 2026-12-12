using System;

namespace HillRacing.Core.Startup
{
    public sealed class StartupProgressCalculator
    {
        public const float UnitySceneActivationThreshold = 0.9f;
        private const float MaxIncompleteProgress = 0.99f;

        private readonly float appInitWeight;
        private readonly float servicesWeight;
        private readonly float sceneLoadWeight;
        private readonly float finalizationWeight;

        public float TargetProgress { get; private set; }
        public float DisplayedProgress { get; private set; }
        public bool IsReadyForCompletion { get; private set; }

        public StartupProgressCalculator(
            float appInitWeight = 0.15f,
            float servicesWeight = 0.15f,
            float sceneLoadWeight = 0.65f,
            float finalizationWeight = 0.05f)
        {
            float sum = appInitWeight + servicesWeight + sceneLoadWeight + finalizationWeight;
            if (sum <= 0.0001f)
            {
                throw new ArgumentException("Stage weights must sum to a positive value.");
            }

            this.appInitWeight = Math.Max(0f, appInitWeight) / sum;
            this.servicesWeight = Math.Max(0f, servicesWeight) / sum;
            this.sceneLoadWeight = Math.Max(0f, sceneLoadWeight) / sum;
            this.finalizationWeight = Math.Max(0f, finalizationWeight) / sum;
        }

        public static float NormalizeUnitySceneProgress(float rawAsyncProgress)
        {
            if (float.IsNaN(rawAsyncProgress) || rawAsyncProgress <= 0f)
            {
                return 0f;
            }

            if (rawAsyncProgress >= UnitySceneActivationThreshold)
            {
                return 1f;
            }

            return rawAsyncProgress / UnitySceneActivationThreshold;
        }

        public void Reset()
        {
            TargetProgress = 0f;
            DisplayedProgress = 0f;
            IsReadyForCompletion = false;
        }

        public float UpdateTarget(
            float appInitFraction,
            float servicesFraction,
            float normalizedSceneFraction,
            float finalizationFraction,
            bool allWorkComplete)
        {
            float init = Clamp01(appInitFraction);
            float services = Clamp01(servicesFraction);
            float scene = Clamp01(normalizedSceneFraction);
            float finalization = allWorkComplete ? Clamp01(finalizationFraction) : Math.Min(Clamp01(finalizationFraction), 0.5f);

            float weighted =
                (init * appInitWeight) +
                (services * servicesWeight) +
                (scene * sceneLoadWeight) +
                (finalization * finalizationWeight);

            if (!allWorkComplete)
            {
                weighted = Math.Min(weighted, MaxIncompleteProgress);
            }
            else
            {
                IsReadyForCompletion = true;
                weighted = 1f;
            }

            if (weighted > TargetProgress)
            {
                TargetProgress = Clamp01(weighted);
            }

            return TargetProgress;
        }

        public float StepDisplayedProgress(float unscaledDeltaTime, float smoothingSpeed)
        {
            if (unscaledDeltaTime <= 0f || smoothingSpeed <= 0f)
            {
                return DisplayedProgress;
            }

            float maxAllowed = IsReadyForCompletion ? 1f : Math.Min(TargetProgress, MaxIncompleteProgress);
            if (DisplayedProgress >= maxAllowed)
            {
                return DisplayedProgress;
            }

            float step = smoothingSpeed * unscaledDeltaTime;
            float next = DisplayedProgress + ((maxAllowed - DisplayedProgress) * Math.Min(1f, step));

            if (maxAllowed - next < 0.002f)
            {
                next = maxAllowed;
            }

            if (next > DisplayedProgress)
            {
                DisplayedProgress = Clamp01(next);
            }

            return DisplayedProgress;
        }

        public int GetDisplayedPercentage()
        {
            if (DisplayedProgress >= 0.999f && IsReadyForCompletion)
            {
                return 100;
            }

            int percent = (int)Math.Floor(DisplayedProgress * 100f);
            if (!IsReadyForCompletion && percent >= 100)
            {
                return 99;
            }

            return Math.Max(0, Math.Min(100, percent));
        }

        private static float Clamp01(float value)
        {
            if (float.IsNaN(value) || value < 0f)
            {
                return 0f;
            }

            return value > 1f ? 1f : value;
        }
    }
}
