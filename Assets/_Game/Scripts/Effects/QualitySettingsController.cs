using HillRacing.Configuration;
using HillRacing.SaveSystem;
using UnityEngine;

namespace HillRacing.Effects
{
    public sealed class QualitySettingsController
    {
        private readonly QualityConfig qualityConfig;
        private GraphicsQualityTier activeTier = GraphicsQualityTier.High;
        private int activeTargetFps = 60;

        public GraphicsQualityTier ActiveTier => activeTier;
        public int ActiveTargetFps => activeTargetFps;
        public QualityTierSettings CurrentPreset => qualityConfig != null
            ? qualityConfig.GetPreset(activeTier)
            : new QualityTierSettings
            {
                tier = activeTier,
                particleDensityScale = 1f,
                decorationDensityScale = 1f,
                enableEnvironmentalWeather = true,
                recommendedTargetFps = activeTargetFps
            };

        public QualitySettingsController(QualityConfig config = null)
        {
            qualityConfig = config;
        }

        public void ApplyFromSettings(PlayerSettingsSaveData settings)
        {
            if (settings == null)
            {
                Apply(GraphicsQualityTier.High, 60);
                return;
            }

            GraphicsQualityTier tier = (GraphicsQualityTier)Mathf.Clamp(settings.qualityLevel, 0, (int)GraphicsQualityTier.High);
            int fps = settings.targetFps <= 35 ? 30 : 60;
            Apply(tier, fps);
        }

        public void Apply(GraphicsQualityTier tier, int targetFps)
        {
            activeTier = tier;
            activeTargetFps = targetFps <= 35 ? 30 : 60;

            Application.targetFrameRate = activeTargetFps;
            QualitySettings.vSyncCount = 0;
        }
    }
}
