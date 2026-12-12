using System;
using UnityEngine;

namespace HillRacing.Configuration
{
    public enum TerrainSurfaceType
    {
        CountrysideGrassDirt = 0,
        Dirt = 1,
        Sand = 2,
        Snow = 3,
        Ice = 4,
        Asphalt = 5,
        Rock = 6
    }

    [CreateAssetMenu(fileName = "Terrain_Config", menuName = "Hill Racing/Terrain/Terrain Config")]
    public sealed class TerrainConfig : ScriptableObject
    {
        [Header("Identification")]
        [SerializeField] private string terrainId = "countryside_default";
        [SerializeField] private string displayName = "Countryside";
        [SerializeField] private TerrainSurfaceType surfaceType = TerrainSurfaceType.CountrysideGrassDirt;
        [SerializeField] private int defaultWorldSeed = 12345;
        [SerializeField] [Min(0.1f)] private float worldUnitsPerMeter = 1.0f;

        [Header("Geometry")]
        [SerializeField] [Min(8f)] private float chunkLength = 40f;
        [SerializeField] [Range(0.1f, 2f)] private float sampleSpacing = 0.25f;
        [SerializeField] private float baseHeight = 0f;
        [SerializeField] [Min(5f)] private float groundDepth = 20f;
        [SerializeField] [Range(0.05f, 1.5f)] private float grassThickness = 0.15f;
        [SerializeField] [Range(0f, 0.25f)] private float grassTopOffset = 0.03f;
        [SerializeField] [Min(4f)] private float safeStartingDistance = 20f;
        [SerializeField] [Min(4f)] private float startTransitionLength = 20f;

        [Header("Noise & Generation Constraints")]
        [SerializeField] [Range(0.01f, 1f)] private float baseNoiseFrequency = 0.045f;
        [SerializeField] [Min(0.1f)] private float initialHillAmplitude = 1.5f;
        [SerializeField] [Min(0.5f)] private float maxHillAmplitude = 8.0f;
        [SerializeField] [Min(4f)] private float initialHillWavelength = 24f;
        [SerializeField] [Min(4f)] private float minHillWavelength = 12f;
        [SerializeField] [Range(0.02f, 2f)] private float secondaryNoiseFrequency = 0.16f;
        [SerializeField] [Min(0f)] private float initialSmallBumpAmplitude = 0.10f;
        [SerializeField] [Min(0f)] private float maxSmallBumpAmplitude = 0.34f;
        [SerializeField] [Range(5f, 45f)] private float initialMaxSlopeDegrees = 15f;
        [SerializeField] [Range(10f, 55f)] private float advancedMaxSlopeDegrees = 40f;
        [SerializeField] [Range(0.04f, 0.6f)] private float maxCurvature = 0.22f;
        [SerializeField] private float minTerrainHeight = -35f;
        [SerializeField] private float maxTerrainHeight = 55f;
        [SerializeField] [Min(12f)] private float macroSegmentLength = 32f;
        [SerializeField] [Min(2f)] private float macroSegmentBlendWidth = 8f;

        [Header("Difficulty Progression")]
        [SerializeField] [Min(100f)] private float maxDifficultyDistanceMeters = 1800f;
        [SerializeField] private AnimationCurve difficultyProgressionCurve = DefaultDifficultyCurve();
        [SerializeField] private AnimationCurve amplitudeProgressionCurve = DefaultLinearCurve();
        [SerializeField] private AnimationCurve frequencyProgressionCurve = DefaultLinearCurve();
        [SerializeField] private AnimationCurve maxSlopeProgressionCurve = DefaultSlopeCurve();
        [SerializeField] [Min(60f)] private float recoveryIntervalMeters = 260f;
        [SerializeField] [Min(10f)] private float recoverySectionLengthMeters = 36f;
        [SerializeField] [Range(0.15f, 0.85f)] private float recoveryAmplitudeMultiplier = 0.38f;

        [Header("Streaming & Object Pooling")]
        [SerializeField] [Range(2, 12)] private int minChunksAhead = 5;
        [SerializeField] [Range(1, 6)] private int minChunksBehind = 2;
        [SerializeField] [Min(4f)] private float generationBufferDistance = 24f;
        [SerializeField] [Range(4, 24)] private int poolPrewarmCount = 9;
        [SerializeField] [Range(6, 32)] private int maxPooledChunks = 16;
        [SerializeField] [Range(1, 8)] private int maxChunksPerFrame = 2;

        [Header("Visuals")]
        [SerializeField] private Material soilMaterial;
        [SerializeField] private Material grassMaterial;
        [SerializeField] private Vector2 soilTextureTiling = new Vector2(0.20f, 0.20f);
        [SerializeField] [Min(0.05f)] private float grassTextureTilingX = 1.0f;
        [SerializeField] private string terrainSortingLayerName = "Terrain";
        [SerializeField] private int soilSortingOrder = 0;
        [SerializeField] private int grassSortingOrder = 1;

        [Header("Physics")]
        [SerializeField] private PhysicsMaterial2D groundPhysicsMaterial;
        [SerializeField] [Range(0, 31)] private int groundLayer = 6;
        [SerializeField] [Range(0f, 0.1f)] private float colliderEdgeRadius = 0f;
        [SerializeField] [Range(0f, 0.1f)] private float colliderSimplificationTolerance = 0f;

        public string TerrainId => terrainId;
        public string DisplayName => displayName;
        public TerrainSurfaceType SurfaceType => surfaceType;
        public int DefaultWorldSeed => defaultWorldSeed;
        public float WorldUnitsPerMeter => worldUnitsPerMeter;

        public float ChunkLength => chunkLength;
        public float SampleSpacing => sampleSpacing;
        public int StepsPerChunk => Mathf.Max(2, Mathf.RoundToInt(chunkLength / Mathf.Max(0.05f, sampleSpacing)));
        public float EffectiveSampleSpacing => chunkLength / StepsPerChunk;
        public float BaseHeight => baseHeight;
        public float GroundDepth => groundDepth;
        public float GrassThickness => grassThickness;
        public float GrassTopOffset => grassTopOffset;
        public float SafeStartingDistance => safeStartingDistance;
        public float StartTransitionLength => startTransitionLength;

        public float BaseNoiseFrequency => baseNoiseFrequency;
        public float InitialHillAmplitude => initialHillAmplitude;
        public float MaxHillAmplitude => maxHillAmplitude;
        public float InitialHillWavelength => initialHillWavelength;
        public float MinHillWavelength => minHillWavelength;
        public float SecondaryNoiseFrequency => secondaryNoiseFrequency;
        public float InitialSmallBumpAmplitude => initialSmallBumpAmplitude;
        public float MaxSmallBumpAmplitude => maxSmallBumpAmplitude;
        public float InitialMaxSlopeDegrees => initialMaxSlopeDegrees;
        public float AdvancedMaxSlopeDegrees => advancedMaxSlopeDegrees;
        public float MaxCurvature => maxCurvature;
        public float MinTerrainHeight => minTerrainHeight;
        public float MaxTerrainHeight => maxTerrainHeight;
        public float MacroSegmentLength => macroSegmentLength;
        public float MacroSegmentBlendWidth => macroSegmentBlendWidth;

        public float MaxDifficultyDistanceMeters => maxDifficultyDistanceMeters;
        public AnimationCurve DifficultyProgressionCurve => difficultyProgressionCurve;
        public AnimationCurve AmplitudeProgressionCurve => amplitudeProgressionCurve;
        public AnimationCurve FrequencyProgressionCurve => frequencyProgressionCurve;
        public AnimationCurve MaxSlopeProgressionCurve => maxSlopeProgressionCurve;
        public float RecoveryIntervalMeters => recoveryIntervalMeters;
        public float RecoverySectionLengthMeters => recoverySectionLengthMeters;
        public float RecoveryAmplitudeMultiplier => recoveryAmplitudeMultiplier;

        public int MinChunksAhead => minChunksAhead;
        public int MinChunksBehind => minChunksBehind;
        public float GenerationBufferDistance => generationBufferDistance;
        public int PoolPrewarmCount => poolPrewarmCount;
        public int MaxPooledChunks => maxPooledChunks;
        public int MaxChunksPerFrame => maxChunksPerFrame;

        public Material SoilMaterial => soilMaterial;
        public Material GrassMaterial => grassMaterial;
        public Vector2 SoilTextureTiling => soilTextureTiling;
        public float GrassTextureTilingX => grassTextureTilingX;
        public string TerrainSortingLayerName => terrainSortingLayerName;
        public int SoilSortingOrder => soilSortingOrder;
        public int GrassSortingOrder => grassSortingOrder;

        public PhysicsMaterial2D GroundPhysicsMaterial => groundPhysicsMaterial;
        public int GroundLayer => groundLayer;
        public float ColliderEdgeRadius => colliderEdgeRadius;
        public float ColliderSimplificationTolerance => colliderSimplificationTolerance;

        public float EvaluateCurveSafe(AnimationCurve curve, float t01)
        {
            float clamped = Mathf.Clamp01(t01);
            if (curve == null || curve.length == 0)
            {
                return clamped;
            }

            return Mathf.Clamp01(curve.Evaluate(clamped));
        }

        public bool Validate(out string errorMessage)
        {
            if (string.IsNullOrWhiteSpace(terrainId))
            {
                errorMessage = "TerrainId must not be empty.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                errorMessage = "DisplayName must not be empty.";
                return false;
            }

            if (worldUnitsPerMeter <= 0f)
            {
                errorMessage = "WorldUnitsPerMeter must be strictly positive.";
                return false;
            }

            if (chunkLength < 8f)
            {
                errorMessage = "ChunkLength must be at least 8 world units.";
                return false;
            }

            if (sampleSpacing <= 0.05f || sampleSpacing > chunkLength * 0.25f)
            {
                errorMessage = "SampleSpacing must be > 0.05 and <= ChunkLength / 4.";
                return false;
            }

            // Verify sampleSpacing divides chunkLength cleanly within tolerance so shared chunk boundaries stay exact.
            float exactSteps = chunkLength / sampleSpacing;
            if (Mathf.Abs(exactSteps - Mathf.Round(exactSteps)) > 0.01f)
            {
                errorMessage = $"ChunkLength ({chunkLength}) must be an integer multiple of SampleSpacing ({sampleSpacing}).";
                return false;
            }

            if (groundDepth < 5f)
            {
                errorMessage = "GroundDepth must be at least 5 world units.";
                return false;
            }

            if (grassThickness <= 0.01f)
            {
                errorMessage = "GrassThickness must be strictly positive.";
                return false;
            }

            if (safeStartingDistance < 4f || startTransitionLength < 4f)
            {
                errorMessage = "SafeStartingDistance and StartTransitionLength must be at least 4 world units.";
                return false;
            }

            if (initialHillAmplitude <= 0f || maxHillAmplitude < initialHillAmplitude)
            {
                errorMessage = "MaxHillAmplitude must be >= InitialHillAmplitude > 0.";
                return false;
            }

            if (minHillWavelength < 4f || initialHillWavelength < minHillWavelength)
            {
                errorMessage = "InitialHillWavelength must be >= MinHillWavelength >= 4.";
                return false;
            }

            if (initialSmallBumpAmplitude < 0f || maxSmallBumpAmplitude < initialSmallBumpAmplitude)
            {
                errorMessage = "MaxSmallBumpAmplitude must be >= InitialSmallBumpAmplitude >= 0.";
                return false;
            }

            if (initialMaxSlopeDegrees <= 0f || advancedMaxSlopeDegrees < initialMaxSlopeDegrees || advancedMaxSlopeDegrees >= 70f)
            {
                errorMessage = "Slope constraints must satisfy 0 < InitialMaxSlopeDegrees <= AdvancedMaxSlopeDegrees < 70.";
                return false;
            }

            if (maxCurvature <= 0.01f)
            {
                errorMessage = "MaxCurvature must be strictly positive.";
                return false;
            }

            if (maxTerrainHeight <= minTerrainHeight + 4f)
            {
                errorMessage = "MaxTerrainHeight must exceed MinTerrainHeight by at least 4 units.";
                return false;
            }

            if (macroSegmentLength < 10f || macroSegmentBlendWidth <= 0f || macroSegmentBlendWidth * 2f > macroSegmentLength)
            {
                errorMessage = "MacroSegmentBlendWidth must be positive and at most half of MacroSegmentLength.";
                return false;
            }

            if (maxDifficultyDistanceMeters <= 10f)
            {
                errorMessage = "MaxDifficultyDistanceMeters must be greater than 10.";
                return false;
            }

            if (recoveryIntervalMeters <= recoverySectionLengthMeters)
            {
                errorMessage = "RecoveryIntervalMeters must be greater than RecoverySectionLengthMeters.";
                return false;
            }

            if (minChunksAhead < 1 || minChunksBehind < 1)
            {
                errorMessage = "MinChunksAhead and MinChunksBehind must be at least 1.";
                return false;
            }

            int minimumActiveWindow = minChunksAhead + minChunksBehind + 1;
            if (poolPrewarmCount < 1 || maxPooledChunks < minimumActiveWindow)
            {
                errorMessage = $"MaxPooledChunks ({maxPooledChunks}) must be at least the minimum active window ({minimumActiveWindow}).";
                return false;
            }

            if (maxChunksPerFrame < 1)
            {
                errorMessage = "MaxChunksPerFrame must be at least 1.";
                return false;
            }

            if (soilTextureTiling.x <= 0f || soilTextureTiling.y <= 0f || grassTextureTilingX <= 0f)
            {
                errorMessage = "Texture tiling values must be strictly positive.";
                return false;
            }

            if (groundLayer < 0 || groundLayer > 31)
            {
                errorMessage = "GroundLayer must be between 0 and 31.";
                return false;
            }

            if (colliderSimplificationTolerance < 0f || colliderEdgeRadius < 0f)
            {
                errorMessage = "Collider simplification tolerance and edge radius must be non-negative.";
                return false;
            }

            errorMessage = string.Empty;
            return true;
        }

        public static TerrainConfig CreateRuntimeInstance(
            string id = "countryside_test",
            string name = "Test Countryside",
            int seed = 12345,
            float chunkLen = 40f,
            float spacing = 0.25f,
            float safeStart = 20f,
            float initialAmp = 1.5f,
            float maxAmp = 8.0f,
            float initialWave = 24f,
            float minWave = 12f,
            float initialSlopeDeg = 15f,
            float advancedSlopeDeg = 40f,
            float curvature = 0.22f,
            int chunksAhead = 5,
            int chunksBehind = 2,
            int prewarm = 9,
            int maxPool = 16,
            Material soilMat = null,
            Material grassMat = null,
            PhysicsMaterial2D groundPhysMat = null)
        {
            TerrainConfig cfg = CreateInstance<TerrainConfig>();
            cfg.terrainId = id;
            cfg.displayName = name;
            cfg.defaultWorldSeed = seed;
            cfg.chunkLength = chunkLen;
            cfg.sampleSpacing = spacing;
            cfg.safeStartingDistance = safeStart;
            cfg.initialHillAmplitude = initialAmp;
            cfg.maxHillAmplitude = maxAmp;
            cfg.initialHillWavelength = initialWave;
            cfg.minHillWavelength = minWave;
            cfg.initialMaxSlopeDegrees = initialSlopeDeg;
            cfg.advancedMaxSlopeDegrees = advancedSlopeDeg;
            cfg.maxCurvature = curvature;
            cfg.minChunksAhead = chunksAhead;
            cfg.minChunksBehind = chunksBehind;
            cfg.poolPrewarmCount = prewarm;
            cfg.maxPooledChunks = maxPool;
            cfg.soilMaterial = soilMat;
            cfg.grassMaterial = grassMat;
            cfg.groundPhysicsMaterial = groundPhysMat;
            cfg.difficultyProgressionCurve = DefaultDifficultyCurve();
            cfg.amplitudeProgressionCurve = DefaultLinearCurve();
            cfg.frequencyProgressionCurve = DefaultLinearCurve();
            cfg.maxSlopeProgressionCurve = DefaultSlopeCurve();
            return cfg;
        }

        private static AnimationCurve DefaultDifficultyCurve()
        {
            return new AnimationCurve(
                new Keyframe(0.00f, 0.00f),
                new Keyframe(0.06f, 0.14f), // ~100 m (Beginner -> Easy)
                new Keyframe(0.17f, 0.34f), // ~300 m (Easy -> Medium)
                new Keyframe(0.39f, 0.64f), // ~700 m (Medium -> Hard)
                new Keyframe(0.83f, 0.94f), // ~1500 m (Hard -> Advanced)
                new Keyframe(1.00f, 1.00f));
        }

        private static AnimationCurve DefaultLinearCurve()
        {
            return AnimationCurve.Linear(0f, 0f, 1f, 1f);
        }

        private static AnimationCurve DefaultSlopeCurve()
        {
            return new AnimationCurve(
                new Keyframe(0.0f, 0.0f),
                new Keyframe(0.4f, 0.45f),
                new Keyframe(0.8f, 0.88f),
                new Keyframe(1.0f, 1.0f));
        }

        private void OnValidate()
        {
            worldUnitsPerMeter = Mathf.Max(0.1f, worldUnitsPerMeter);
            chunkLength = Mathf.Max(8f, chunkLength);
            sampleSpacing = Mathf.Clamp(sampleSpacing, 0.1f, Mathf.Max(0.1f, chunkLength * 0.25f));
            groundDepth = Mathf.Max(5f, groundDepth);
            grassThickness = Mathf.Clamp(grassThickness, 0.05f, 1.5f);
            safeStartingDistance = Mathf.Max(4f, safeStartingDistance);
            startTransitionLength = Mathf.Max(4f, startTransitionLength);
            initialHillAmplitude = Mathf.Max(0.1f, initialHillAmplitude);
            maxHillAmplitude = Mathf.Max(initialHillAmplitude, maxHillAmplitude);
            minHillWavelength = Mathf.Max(4f, minHillWavelength);
            initialHillWavelength = Mathf.Max(minHillWavelength, initialHillWavelength);
            initialSmallBumpAmplitude = Mathf.Max(0f, initialSmallBumpAmplitude);
            maxSmallBumpAmplitude = Mathf.Max(initialSmallBumpAmplitude, maxSmallBumpAmplitude);
            initialMaxSlopeDegrees = Mathf.Clamp(initialMaxSlopeDegrees, 5f, 45f);
            advancedMaxSlopeDegrees = Mathf.Clamp(advancedMaxSlopeDegrees, initialMaxSlopeDegrees, 55f);
            maxCurvature = Mathf.Clamp(maxCurvature, 0.04f, 0.6f);
            maxTerrainHeight = Mathf.Max(minTerrainHeight + 4f, maxTerrainHeight);
            macroSegmentLength = Mathf.Max(12f, macroSegmentLength);
            macroSegmentBlendWidth = Mathf.Clamp(macroSegmentBlendWidth, 2f, macroSegmentLength * 0.5f);
            maxDifficultyDistanceMeters = Mathf.Max(100f, maxDifficultyDistanceMeters);
            recoverySectionLengthMeters = Mathf.Max(10f, recoverySectionLengthMeters);
            recoveryIntervalMeters = Mathf.Max(recoverySectionLengthMeters + 20f, recoveryIntervalMeters);
            minChunksAhead = Mathf.Clamp(minChunksAhead, 2, 12);
            minChunksBehind = Mathf.Clamp(minChunksBehind, 1, 6);
            int minWindow = minChunksAhead + minChunksBehind + 1;
            poolPrewarmCount = Mathf.Clamp(poolPrewarmCount, minWindow, 24);
            maxPooledChunks = Mathf.Max(poolPrewarmCount, maxPooledChunks);
            maxChunksPerFrame = Mathf.Clamp(maxChunksPerFrame, 1, 8);
            soilTextureTiling.x = Mathf.Max(0.01f, soilTextureTiling.x);
            soilTextureTiling.y = Mathf.Max(0.01f, soilTextureTiling.y);
            grassTextureTilingX = Mathf.Max(0.05f, grassTextureTilingX);
            groundLayer = Mathf.Clamp(groundLayer, 0, 31);
            colliderEdgeRadius = Mathf.Max(0f, colliderEdgeRadius);
            colliderSimplificationTolerance = Mathf.Max(0f, colliderSimplificationTolerance);
        }
    }
}
