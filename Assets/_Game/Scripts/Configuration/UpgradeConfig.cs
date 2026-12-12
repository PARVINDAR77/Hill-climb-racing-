using UnityEngine;

namespace HillRacing.Configuration
{
    public enum UpgradeCategory
    {
        Engine = 0,
        Suspension = 1,
        Tires = 2,
        Drivetrain = 3
    }

    [CreateAssetMenu(fileName = "UpgradeConfig_Default", menuName = "Hill Racing/Progression/Upgrade Config")]
    public sealed class UpgradeConfig : ScriptableObject
    {
        [Header("Level Limits")]
        [SerializeField] [Range(1, 20)] private int maxLevel = 10;

        [Header("Cost Progression")]
        [SerializeField] [Min(50)] private int baseUpgradeCost = 500;
        [SerializeField] [Range(1.1f, 2.0f)] private float costGrowthFactor = 1.48f;
        [SerializeField] [Min(10)] private int costRoundingStep = 50;

        [Header("Engine Multipliers (Level 0 -> Max)")]
        [SerializeField] [Range(1.0f, 3.0f)] private float maxEngineTorqueMultiplier = 2.20f;
        [SerializeField] [Range(1.0f, 2.5f)] private float maxForwardSpeedMultiplier = 1.85f;
        [SerializeField] [Range(1.0f, 2.5f)] private float maxMotorSpeedMultiplier = 1.95f;

        [Header("Suspension Multipliers (Level 0 -> Max)")]
        [SerializeField] [Range(1.0f, 2.0f)] private float maxSuspensionFrequencyMultiplier = 1.35f;
        [SerializeField] [Range(1.0f, 1.8f)] private float maxSuspensionDampingMultiplier = 1.30f;

        [Header("Tires Multipliers (Level 0 -> Max)")]
        [SerializeField] [Range(1.0f, 2.0f)] private float maxTireFrictionMultiplier = 1.45f;
        [SerializeField] [Range(1.0f, 2.0f)] private float maxAccelerationResponseMultiplier = 1.45f;

        [Header("Drivetrain / Fuel Efficiency Multipliers (Level 0 -> Max)")]
        [SerializeField] [Range(1.0f, 2.0f)] private float maxDrivetrainTorqueMultiplier = 1.35f;
        [SerializeField] [Range(1.0f, 2.0f)] private float maxFuelCapacityMultiplier = 1.55f;
        [SerializeField] [Range(1.0f, 2.0f)] private float maxAirControlMultiplier = 1.45f;

        public int MaxLevel => maxLevel;
        public int BaseUpgradeCost => baseUpgradeCost;
        public float CostGrowthFactor => costGrowthFactor;
        public int CostRoundingStep => costRoundingStep;
        public float MaxEngineTorqueMultiplier => maxEngineTorqueMultiplier;
        public float MaxForwardSpeedMultiplier => maxForwardSpeedMultiplier;
        public float MaxMotorSpeedMultiplier => maxMotorSpeedMultiplier;
        public float MaxSuspensionFrequencyMultiplier => maxSuspensionFrequencyMultiplier;
        public float MaxSuspensionDampingMultiplier => maxSuspensionDampingMultiplier;
        public float MaxTireFrictionMultiplier => maxTireFrictionMultiplier;
        public float MaxAccelerationResponseMultiplier => maxAccelerationResponseMultiplier;
        public float MaxDrivetrainTorqueMultiplier => maxDrivetrainTorqueMultiplier;
        public float MaxFuelCapacityMultiplier => maxFuelCapacityMultiplier;
        public float MaxAirControlMultiplier => maxAirControlMultiplier;

        public int GetUpgradeCost(UpgradeCategory category, int currentLevel)
        {
            if (currentLevel < 0 || currentLevel >= maxLevel)
            {
                return 0;
            }

            float categoryBias = category switch
            {
                UpgradeCategory.Engine => 1.00f,
                UpgradeCategory.Suspension => 0.95f,
                UpgradeCategory.Tires => 0.95f,
                UpgradeCategory.Drivetrain => 1.05f,
                _ => 1.00f
            };

            double raw = baseUpgradeCost * categoryBias * System.Math.Pow(costGrowthFactor, currentLevel);
            int step = Mathf.Max(10, costRoundingStep);
            long rounded = (long)(System.Math.Round(raw / step) * step);
            return (int)System.Math.Max(step, System.Math.Min(int.MaxValue / 2, rounded));
        }

        public float GetNormalizedProgress(int level)
        {
            if (maxLevel <= 0)
            {
                return 0f;
            }

            return Mathf.Clamp01((float)Mathf.Clamp(level, 0, maxLevel) / maxLevel);
        }

        public float EvaluateMultiplier(float maxMultiplier, int level)
        {
            float t = GetNormalizedProgress(level);
            return Mathf.Lerp(1f, Mathf.Max(1f, maxMultiplier), t);
        }

        public bool Validate(out string errorMessage)
        {
            if (maxLevel < 1 || maxLevel > 25)
            {
                errorMessage = "MaxLevel must be between 1 and 25.";
                return false;
            }

            if (baseUpgradeCost <= 0 || costGrowthFactor < 1.0f || costRoundingStep <= 0)
            {
                errorMessage = "Upgrade cost configuration must have positive base cost, step, and growth >= 1.0.";
                return false;
            }

            errorMessage = string.Empty;
            return true;
        }

        public static UpgradeConfig CreateRuntimeInstance(
            int maxLvl = 10,
            int baseCost = 500,
            float growth = 1.48f)
        {
            UpgradeConfig cfg = CreateInstance<UpgradeConfig>();
            cfg.maxLevel = maxLvl;
            cfg.baseUpgradeCost = baseCost;
            cfg.costGrowthFactor = growth;
            return cfg;
        }

        private void OnValidate()
        {
            maxLevel = Mathf.Clamp(maxLevel, 1, 20);
            baseUpgradeCost = Mathf.Max(50, baseUpgradeCost);
            costGrowthFactor = Mathf.Clamp(costGrowthFactor, 1.1f, 2.0f);
            costRoundingStep = Mathf.Max(10, costRoundingStep);
        }
    }
}
