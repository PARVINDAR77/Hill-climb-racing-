using System;
using HillRacing.Configuration;
using UnityEngine;

namespace HillRacing.Terrain.Generation
{
    public enum TerrainDifficultyTier
    {
        Beginner = 0,
        Easy = 1,
        Medium = 2,
        Hard = 3,
        Advanced = 4
    }

    public readonly struct TerrainDifficultySample
    {
        public float DistanceMeters { get; }
        public float Difficulty01 { get; }
        public TerrainDifficultyTier Tier { get; }
        public float HillAmplitude { get; }
        public float HillWavelength { get; }
        public float SmallBumpAmplitude { get; }
        public float MaxSlopeDegrees { get; }
        public float MaxSlopeTangent { get; }
        public float MaxCurvature { get; }
        public float RecoveryFactor { get; }

        public TerrainDifficultySample(
            float distanceMeters,
            float difficulty01,
            TerrainDifficultyTier tier,
            float hillAmplitude,
            float hillWavelength,
            float smallBumpAmplitude,
            float maxSlopeDegrees,
            float maxCurvature,
            float recoveryFactor)
        {
            DistanceMeters = distanceMeters;
            Difficulty01 = difficulty01;
            Tier = tier;
            HillAmplitude = hillAmplitude;
            HillWavelength = hillWavelength;
            SmallBumpAmplitude = smallBumpAmplitude;
            MaxSlopeDegrees = maxSlopeDegrees;
            MaxSlopeTangent = Mathf.Tan(maxSlopeDegrees * Mathf.Deg2Rad);
            MaxCurvature = maxCurvature;
            RecoveryFactor = recoveryFactor;
        }
    }

    /// <summary>
    /// Deterministic, position-only difficulty evaluator.
    /// Computes smooth distance-based terrain parameters that plateau cleanly
    /// and never depend on speed, framerate, or chunk generation order.
    /// </summary>
    public sealed class TerrainDifficultyController
    {
        private readonly TerrainConfig config;

        public TerrainDifficultyController(TerrainConfig terrainConfig)
        {
            config = terrainConfig ?? throw new ArgumentNullException(nameof(terrainConfig));
        }

        public TerrainDifficultySample Evaluate(double worldX)
        {
            double unitsPerMeter = Math.Max(0.01, config.WorldUnitsPerMeter);
            double distanceMeters = Math.Abs(worldX) / unitsPerMeter;
            float distanceF = (float)Math.Min(distanceMeters, 1_000_000.0);

            float normalizedDistance = Mathf.Clamp01((float)(distanceMeters / Math.Max(1.0, config.MaxDifficultyDistanceMeters)));
            float difficulty01 = config.EvaluateCurveSafe(config.DifficultyProgressionCurve, normalizedDistance);

            float ampT = config.EvaluateCurveSafe(config.AmplitudeProgressionCurve, difficulty01);
            float freqT = config.EvaluateCurveSafe(config.FrequencyProgressionCurve, difficulty01);
            float slopeT = config.EvaluateCurveSafe(config.MaxSlopeProgressionCurve, difficulty01);

            float recoveryFactor = EvaluateRecoveryFactor(distanceMeters);
            float effectiveAmpScale = Mathf.Lerp(1f, config.RecoveryAmplitudeMultiplier, recoveryFactor);

            float amplitude = Mathf.Lerp(config.InitialHillAmplitude, config.MaxHillAmplitude, ampT) * effectiveAmpScale;
            float wavelength = Mathf.Lerp(config.InitialHillWavelength, config.MinHillWavelength, freqT);
            // Gently widen wavelength during recovery windows for relaxed rolling crests.
            wavelength = Mathf.Lerp(wavelength, config.InitialHillWavelength, recoveryFactor * 0.55f);

            float bumpAmplitude = Mathf.Lerp(config.InitialSmallBumpAmplitude, config.MaxSmallBumpAmplitude, difficulty01) * (1f - (recoveryFactor * 0.65f));
            float maxSlopeDeg = Mathf.Lerp(config.InitialMaxSlopeDegrees, config.AdvancedMaxSlopeDegrees, slopeT);
            maxSlopeDeg = Mathf.Lerp(maxSlopeDeg, config.InitialMaxSlopeDegrees, recoveryFactor * 0.6f);

            // Allow lively rolling crests right out of spawn while never exceeding configured vehicle-safe MaxCurvature.
            float maxCurvature = Mathf.Lerp(config.MaxCurvature * 0.85f, config.MaxCurvature, difficulty01);

            TerrainDifficultyTier tier = ClassifyTier(distanceF);

            return new TerrainDifficultySample(
                distanceMeters: distanceF,
                difficulty01: difficulty01,
                tier: tier,
                hillAmplitude: amplitude,
                hillWavelength: wavelength,
                smallBumpAmplitude: bumpAmplitude,
                maxSlopeDegrees: maxSlopeDeg,
                maxCurvature: maxCurvature,
                recoveryFactor: recoveryFactor);
        }

        public static TerrainDifficultyTier ClassifyTier(float distanceMeters)
        {
            if (distanceMeters < 100f)
            {
                return TerrainDifficultyTier.Beginner;
            }

            if (distanceMeters < 300f)
            {
                return TerrainDifficultyTier.Easy;
            }

            if (distanceMeters < 700f)
            {
                return TerrainDifficultyTier.Medium;
            }

            if (distanceMeters < 1500f)
            {
                return TerrainDifficultyTier.Hard;
            }

            return TerrainDifficultyTier.Advanced;
        }

        private float EvaluateRecoveryFactor(double distanceMeters)
        {
            // No recovery cadence needed inside the beginner opening zone.
            if (distanceMeters < 160.0)
            {
                return 0f;
            }

            double interval = Math.Max(60.0, config.RecoveryIntervalMeters);
            double length = Math.Max(10.0, config.RecoverySectionLengthMeters);
            double phase = (distanceMeters - 160.0) % interval;
            if (phase < 0.0 || phase >= length)
            {
                return 0f;
            }

            double t = phase / length;
            double edge = 0.25;
            if (t < edge)
            {
                return (float)QuinticSmoothStep(t / edge);
            }

            if (t > 1.0 - edge)
            {
                return (float)QuinticSmoothStep((1.0 - t) / edge);
            }

            return 1f;
        }

        private static double QuinticSmoothStep(double t)
        {
            if (t <= 0.0)
            {
                return 0.0;
            }

            if (t >= 1.0)
            {
                return 1.0;
            }

            return t * t * t * (t * (t * 6.0 - 15.0) + 10.0);
        }
    }
}
