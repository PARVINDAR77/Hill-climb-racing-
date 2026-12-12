using HillRacing.Configuration;
using UnityEngine;

namespace HillRacing.Upgrades
{
    /// <summary>
    /// Computed immutable runtime vehicle stats derived from base VehicleConfig + saved upgrade levels.
    /// Guarantees base ScriptableObject assets are never mutated at runtime and physics bounds stay safe.
    /// </summary>
    public readonly struct VehicleRuntimeStats
    {
        public readonly int EngineLevel;
        public readonly int SuspensionLevel;
        public readonly int TiresLevel;
        public readonly int DrivetrainLevel;

        public readonly float MaxMotorTorque;
        public readonly float MaxMotorSpeed;
        public readonly float MaxForwardSpeed;
        public readonly float AccelerationResponse;
        public readonly float SuspensionFrequencyMultiplier;
        public readonly float SuspensionDampingMultiplier;
        public readonly float TireFrictionMultiplier;
        public readonly float AirRotationTorque;
        public readonly float FuelCapacity;
        public readonly VehicleDrivetrainMode EffectiveDrivetrainMode;

        public VehicleRuntimeStats(
            int engineLevel,
            int suspensionLevel,
            int tiresLevel,
            int drivetrainLevel,
            float maxMotorTorque,
            float maxMotorSpeed,
            float maxForwardSpeed,
            float accelerationResponse,
            float suspensionFrequencyMultiplier,
            float suspensionDampingMultiplier,
            float tireFrictionMultiplier,
            float airRotationTorque,
            float fuelCapacity,
            VehicleDrivetrainMode effectiveDrivetrainMode)
        {
            EngineLevel = engineLevel;
            SuspensionLevel = suspensionLevel;
            TiresLevel = tiresLevel;
            DrivetrainLevel = drivetrainLevel;
            MaxMotorTorque = maxMotorTorque;
            MaxMotorSpeed = maxMotorSpeed;
            MaxForwardSpeed = maxForwardSpeed;
            AccelerationResponse = accelerationResponse;
            SuspensionFrequencyMultiplier = suspensionFrequencyMultiplier;
            SuspensionDampingMultiplier = suspensionDampingMultiplier;
            TireFrictionMultiplier = tireFrictionMultiplier;
            AirRotationTorque = airRotationTorque;
            FuelCapacity = fuelCapacity;
            EffectiveDrivetrainMode = effectiveDrivetrainMode;
        }

        public static VehicleRuntimeStats FromBaseConfig(VehicleConfig config)
        {
            return Build(config, null, 0, 0, 0, 0);
        }

        public static VehicleRuntimeStats Build(
            VehicleConfig config,
            UpgradeConfig upgradeConfig,
            int engineLevel,
            int suspensionLevel,
            int tiresLevel,
            int drivetrainLevel)
        {
            if (config == null)
            {
                return new VehicleRuntimeStats(0, 0, 0, 0, 150f, 1000f, 12f, 6f, 1f, 1f, 1f, 18f, 100f, VehicleDrivetrainMode.RearWheelDrive);
            }

            int maxLevel = upgradeConfig != null ? upgradeConfig.MaxLevel : 10;
            int eLvl = Mathf.Clamp(engineLevel, 0, maxLevel);
            int sLvl = Mathf.Clamp(suspensionLevel, 0, maxLevel);
            int tLvl = Mathf.Clamp(tiresLevel, 0, maxLevel);
            int dLvl = Mathf.Clamp(drivetrainLevel, 0, maxLevel);

            float engineTorqueMult = upgradeConfig != null
                ? upgradeConfig.EvaluateMultiplier(upgradeConfig.MaxEngineTorqueMultiplier, eLvl)
                : 1f;
            float speedMult = upgradeConfig != null
                ? upgradeConfig.EvaluateMultiplier(upgradeConfig.MaxForwardSpeedMultiplier, eLvl)
                : 1f;
            float motorSpeedMult = upgradeConfig != null
                ? upgradeConfig.EvaluateMultiplier(upgradeConfig.MaxMotorSpeedMultiplier, eLvl)
                : 1f;

            float suspFreqMult = upgradeConfig != null
                ? upgradeConfig.EvaluateMultiplier(upgradeConfig.MaxSuspensionFrequencyMultiplier, sLvl)
                : 1f;
            float suspDampMult = upgradeConfig != null
                ? upgradeConfig.EvaluateMultiplier(upgradeConfig.MaxSuspensionDampingMultiplier, sLvl)
                : 1f;

            float engineAccelMult = upgradeConfig != null
                ? upgradeConfig.EvaluateMultiplier(1.40f, eLvl)
                : 1f;
            float tireFrictionMult = upgradeConfig != null
                ? upgradeConfig.EvaluateMultiplier(upgradeConfig.MaxTireFrictionMultiplier, tLvl)
                : 1f;
            float accelMult = upgradeConfig != null
                ? upgradeConfig.EvaluateMultiplier(upgradeConfig.MaxAccelerationResponseMultiplier, tLvl)
                : 1f;

            float driveTorqueMult = upgradeConfig != null
                ? upgradeConfig.EvaluateMultiplier(upgradeConfig.MaxDrivetrainTorqueMultiplier, dLvl)
                : 1f;
            float fuelMult = upgradeConfig != null
                ? upgradeConfig.EvaluateMultiplier(upgradeConfig.MaxFuelCapacityMultiplier, dLvl)
                : 1f;
            float airMult = upgradeConfig != null
                ? upgradeConfig.EvaluateMultiplier(upgradeConfig.MaxAirControlMultiplier, dLvl)
                : 1f;

            // At drivetrain level 3+, RWD/FWD vehicles unlock All-Wheel Drive power delivery!
            VehicleDrivetrainMode effectiveDrive = config.DrivetrainMode;
            if (dLvl >= 3)
            {
                effectiveDrive = VehicleDrivetrainMode.AllWheelDrive;
            }

            float computedForwardSpeed = Mathf.Clamp(config.MaxForwardSpeed * speedMult, 2f, 45f);
            float avgRadius = Mathf.Max(0.15f, (config.FrontWheelRadius + config.RearWheelRadius) * 0.5f);
            float requiredMotorDegPerSec = (computedForwardSpeed / avgRadius) * Mathf.Rad2Deg * 1.12f;
            float computedMotorSpeed = Mathf.Clamp(
                Mathf.Max(config.MaxMotorSpeed * motorSpeedMult, requiredMotorDegPerSec),
                100f,
                7500f);

            return new VehicleRuntimeStats(
                engineLevel: eLvl,
                suspensionLevel: sLvl,
                tiresLevel: tLvl,
                drivetrainLevel: dLvl,
                maxMotorTorque: Mathf.Clamp(config.MaxMotorTorque * engineTorqueMult * driveTorqueMult, 10f, 2400f),
                maxMotorSpeed: computedMotorSpeed,
                maxForwardSpeed: computedForwardSpeed,
                accelerationResponse: Mathf.Clamp(config.AccelerationResponse * accelMult * engineAccelMult, 1f, 36f),
                suspensionFrequencyMultiplier: Mathf.Clamp(suspFreqMult, 0.6f, 2.2f),
                suspensionDampingMultiplier: Mathf.Clamp(suspDampMult, 0.6f, 2.0f),
                tireFrictionMultiplier: Mathf.Clamp(tireFrictionMult, 0.7f, 2.2f),
                airRotationTorque: Mathf.Clamp(config.AirRotationTorque * airMult, 0f, 140f),
                fuelCapacity: Mathf.Clamp(config.FuelCapacity * fuelMult, 20f, 320f),
                effectiveDrivetrainMode: effectiveDrive);
        }
    }
}
