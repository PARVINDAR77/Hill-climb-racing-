using System;
using UnityEngine;

namespace HillRacing.Configuration
{
    public enum GraphicsQualityTier
    {
        Low = 0,
        Medium = 1,
        High = 2
    }

    [Serializable]
    public struct QualityTierSettings
    {
        public GraphicsQualityTier tier;
        [Range(0.25f, 1.0f)] public float particleDensityScale;
        [Range(0.25f, 1.0f)] public float decorationDensityScale;
        public bool enableEnvironmentalWeather;
        public int recommendedTargetFps;
    }

    [CreateAssetMenu(fileName = "QualityConfig_Default", menuName = "Hill Racing/Configuration/Quality Config")]
    public sealed class QualityConfig : ScriptableObject
    {
        [SerializeField] private QualityTierSettings lowPreset = new QualityTierSettings
        {
            tier = GraphicsQualityTier.Low,
            particleDensityScale = 0.40f,
            decorationDensityScale = 0.50f,
            enableEnvironmentalWeather = false,
            recommendedTargetFps = 30
        };

        [SerializeField] private QualityTierSettings mediumPreset = new QualityTierSettings
        {
            tier = GraphicsQualityTier.Medium,
            particleDensityScale = 0.75f,
            decorationDensityScale = 0.80f,
            enableEnvironmentalWeather = true,
            recommendedTargetFps = 60
        };

        [SerializeField] private QualityTierSettings highPreset = new QualityTierSettings
        {
            tier = GraphicsQualityTier.High,
            particleDensityScale = 1.00f,
            decorationDensityScale = 1.00f,
            enableEnvironmentalWeather = true,
            recommendedTargetFps = 60
        };

        public QualityTierSettings GetPreset(GraphicsQualityTier tier)
        {
            return tier switch
            {
                GraphicsQualityTier.Low => lowPreset,
                GraphicsQualityTier.Medium => mediumPreset,
                _ => highPreset
            };
        }

        public bool Validate(out string errorMessage)
        {
            if (lowPreset.particleDensityScale <= 0f || mediumPreset.particleDensityScale <= 0f || highPreset.particleDensityScale <= 0f)
            {
                errorMessage = "Quality preset particle density scales must be positive.";
                return false;
            }

            errorMessage = string.Empty;
            return true;
        }

        public static QualityConfig CreateRuntimeInstance()
        {
            return CreateInstance<QualityConfig>();
        }
    }
}
