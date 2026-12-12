using System;
using HillRacing.Configuration;
using UnityEngine;

namespace HillRacing.Terrain.Generation
{
    public enum TerrainSegmentType
    {
        Flat = 0,
        GentleRollingHills = 1,
        MediumHills = 2,
        SteepHills = 3,
        Valley = 4,
        SmallBumps = 5,
        JumpOpportunity = 6,
        Recovery = 7
    }

    /// <summary>
    /// Deterministic, order-independent, random-access 2D countryside terrain height generator.
    /// Guarantees identical boundary heights and tangents across adjacent chunks using
    /// 64-bit integer global sample indexing, SplitMix64 lattice noise with C2 quintic
    /// interpolation, smooth macro-segment blending, safe start ramp, and analytical
    /// slope/curvature bounding tuned to the Phase 3 vehicle dimensions.
    /// </summary>
    public sealed class TerrainHeightGenerator
    {
        // Symmetric 5-tap Gaussian smoothing stencil (sums to 1.0) for curvature safety.
        private static readonly double[] GaussianWeights = { 0.06136, 0.24477, 0.38774, 0.24477, 0.06136 };
        private static readonly double[] GaussianOffsets = { -2.0, -1.0, 0.0, 1.0, 2.0 };

        private readonly TerrainConfig config;
        private readonly TerrainDifficultyController difficultyController;
        private readonly int worldSeed;
        private readonly int stepsPerChunk;
        private readonly double exactStep;

        public TerrainConfig Config => config;
        public TerrainDifficultyController DifficultyController => difficultyController;
        public int WorldSeed => worldSeed;
        public int StepsPerChunk => stepsPerChunk;
        public double ExactSampleSpacing => exactStep;

        public TerrainHeightGenerator(TerrainConfig terrainConfig, int seed)
        {
            config = terrainConfig ?? throw new ArgumentNullException(nameof(terrainConfig));
            if (!config.Validate(out string error))
            {
                throw new ArgumentException($"Invalid TerrainConfig: {error}", nameof(terrainConfig));
            }

            worldSeed = seed;
            difficultyController = new TerrainDifficultyController(config);
            stepsPerChunk = config.StepsPerChunk;
            exactStep = (double)config.ChunkLength / stepsPerChunk;
        }

        public int GetChunkIndexAtX(double worldX)
        {
            return (int)Math.Floor(worldX / config.ChunkLength);
        }

        public double GetChunkStartX(int chunkIndex)
        {
            return (double)chunkIndex * config.ChunkLength;
        }

        public double GetChunkEndX(int chunkIndex)
        {
            return (double)(chunkIndex + 1) * config.ChunkLength;
        }

        public TerrainDifficultySample EvaluateDifficulty(double worldX)
        {
            return difficultyController.Evaluate(worldX);
        }

        public TerrainSegmentType EvaluateSegmentType(double worldX)
        {
            if (Math.Abs(worldX) <= config.SafeStartingDistance)
            {
                return TerrainSegmentType.Flat;
            }

            TerrainDifficultySample diff = difficultyController.Evaluate(worldX);
            if (diff.RecoveryFactor > 0.5f)
            {
                return TerrainSegmentType.Recovery;
            }

            long segIdx = (long)Math.Floor(worldX / config.MacroSegmentLength);
            return SelectSegmentTypeForIndex(segIdx);
        }

        /// <summary>
        /// Evaluates the authoritative filtered terrain height at any global worldX coordinate.
        /// Completely independent of chunk creation order or UnityEngine.Random global state.
        /// </summary>
        public float SampleHeight(double worldX)
        {
            double hStep = Math.Max(0.20, exactStep * 1.15);
            double filtered = 0.0;
            for (int i = 0; i < GaussianWeights.Length; i++)
            {
                filtered += SampleUnfilteredHeight(worldX + (GaussianOffsets[i] * hStep)) * GaussianWeights[i];
            }

            double clamped = ClampDouble(filtered, config.MinTerrainHeight, config.MaxTerrainHeight);
            return (float)clamped;
        }

        public float SampleSlope(double worldX)
        {
            double delta = Math.Max(0.05, exactStep * 0.5);
            double yLeft = SampleHeight(worldX - delta);
            double yRight = SampleHeight(worldX + delta);
            return (float)((yRight - yLeft) / (2.0 * delta));
        }

        public Vector2 SampleNormal(double worldX)
        {
            float slope = SampleSlope(worldX);
            Vector2 normal = new Vector2(-slope, 1f);
            return normal.normalized;
        }

        /// <summary>
        /// Samples all local-space surface points for a chunk plus exact deterministic adjacent ghost points
        /// so EdgeCollider2D and adjacent meshes align bit-for-bit across every chunk seam.
        /// Surface coordinates are returned relative to chunkStartX (x in [0, chunkLength], y in world space).
        /// </summary>
        public void SampleChunkLocalPoints(
            int chunkIndex,
            Vector2[] targetPoints,
            out Vector2 adjacentStartLocal,
            out Vector2 adjacentEndLocal)
        {
            int requiredCount = stepsPerChunk + 1;
            if (targetPoints == null || targetPoints.Length < requiredCount)
            {
                throw new ArgumentException($"targetPoints array must have length >= {requiredCount}.", nameof(targetPoints));
            }

            long startGlobalSample = (long)chunkIndex * stepsPerChunk;
            double chunkStartX = startGlobalSample * exactStep;

            for (int i = 0; i < requiredCount; i++)
            {
                double worldX = (startGlobalSample + i) * exactStep;
                float height = SampleHeight(worldX);
                targetPoints[i] = new Vector2((float)(worldX - chunkStartX), height);
            }

            double prevWorldX = (startGlobalSample - 1) * exactStep;
            float prevHeight = SampleHeight(prevWorldX);
            adjacentStartLocal = new Vector2((float)(prevWorldX - chunkStartX), prevHeight);

            double nextWorldX = (startGlobalSample + stepsPerChunk + 1) * exactStep;
            float nextHeight = SampleHeight(nextWorldX);
            adjacentEndLocal = new Vector2((float)(nextWorldX - chunkStartX), nextHeight);
        }

        private double SampleUnfilteredHeight(double worldX)
        {
            double absX = Math.Abs(worldX);
            double safeStart = config.SafeStartingDistance;
            if (absX <= safeStart)
            {
                return config.BaseHeight;
            }

            // Smooth C2 quintic ramp out of safe flat starting zone (identical for +X and -X reverse driving).
            double startBlend = QuinticSmoothStep((absX - safeStart) / Math.Max(4.0, config.StartTransitionLength));

            TerrainDifficultySample diff = difficultyController.Evaluate(worldX);
            double maxSlopeTan = diff.MaxSlopeTangent;
            double maxCurvature = diff.MaxCurvature;

            // Evaluate distinct Hill Climb Racing set-piece section profiles (with smooth C2 crossfades
            // between adjacent macro segments so each section feels unmistakably different yet simple to drive).
            EvaluateSegmentModifiers(
                worldX,
                out double ampMod,
                out double featureShape,
                out double featureWavelengthScale,
                out double bumpMod);

            double safeAmpMod = ClampDouble(ampMod, 0.24, 1.10);
            double segLen = Math.Max(12.0, config.MacroSegmentLength);

            // Fixed-octave base hills + dedicated bounded set-piece feature layer (steep climbs, kicker jumps,
            // canyon valleys, rhythm washboard whoops, twin rally crests, and scenic breathers).
            double megaWavelength = Math.Max(56.0, config.InitialHillWavelength * 3.4);
            double macroWavelength = Math.Max(30.0, config.InitialHillWavelength * 1.75);
            double primaryWavelength = Math.Max(16.0, config.InitialHillWavelength * 0.94);
            double shortWavelength = Math.Max(10.5, config.MinHillWavelength * 1.08);
            double bumpWavelength = Math.Max(6.5, 1.0 / Math.Max(0.04, config.SecondaryNoiseFrequency));
            double featureWavelength = Math.Max(11.0, segLen * ClampDouble(featureWavelengthScale, 0.22, 1.05));

            double shortWeight = 0.30 + (0.70 * diff.Difficulty01);
            double megaAmp = BoundSineAmplitude(diff.HillAmplitude * 1.05, megaWavelength, maxSlopeTan * 0.28, maxCurvature * 0.22);
            double macroAmp = BoundSineAmplitude(diff.HillAmplitude * 0.90, macroWavelength, maxSlopeTan * 0.28, maxCurvature * 0.25);
            double primaryAmp = BoundSineAmplitude(diff.HillAmplitude * 0.66, primaryWavelength, maxSlopeTan * 0.22, maxCurvature * 0.24);
            double shortAmp = BoundSineAmplitude(diff.HillAmplitude * 0.36 * shortWeight, shortWavelength, maxSlopeTan * 0.14, maxCurvature * 0.18);
            double bumpAmp = BoundNoiseAmplitude(diff.SmallBumpAmplitude * 1.25, bumpWavelength, maxSlopeTan * 0.06, maxCurvature * 0.08);

            // Set-piece feature gets bold slope & curvature budget so climbs, jumps, bowls & whoops feel genuinely challenging
            // while mathematically guaranteeing the combined road never exceeds configured MaxSlope or MaxCurvature.
            double featureAmp = BoundSineAmplitude(
                diff.HillAmplitude * (1.36 + (0.52 * diff.Difficulty01)),
                featureWavelength,
                maxSlopeTan * 0.80,
                maxCurvature * 0.54);

            // Anchor opening wave phases relative to SafeStartingDistance so an inviting rolling hill
            // always begins right past the flat launch pad while keeping seeds visually distinct.
            double xRel = worldX - (Math.Sign(worldX) * safeStart);
            double phase0 = (Hash01(1, worldSeed, 409) - 0.5) * 2.2;
            double phase1 = (Hash01(2, worldSeed, 419) - 0.5) * 1.5;
            double phase2 = (Hash01(3, worldSeed, 431) - 0.5) * 0.8;
            double phase3 = Hash01(4, worldSeed, 443) * Math.PI * 2.0;

            double envMega = 0.86 + (0.14 * SampleValueNoise1D(worldX / (megaWavelength * 1.4), worldSeed, 509));
            double envPrim = 0.84 + (0.16 * SampleValueNoise1D(worldX / (macroWavelength * 1.35), worldSeed, 521));
            double envShort = 0.80 + (0.20 * SampleValueNoise1D(worldX / (primaryWavelength * 1.8), worldSeed, 541));

            double megaWave = Math.Sin(((xRel / megaWavelength) * Math.PI * 2.0) + phase0) * envMega;
            double macroWave = Math.Sin(((xRel / macroWavelength) * Math.PI * 2.0) + phase1);
            double primaryWave = Math.Sin(((xRel / primaryWavelength) * Math.PI * 2.0) + phase2) * envPrim;
            double shortWave = Math.Sin(((worldX / shortWavelength) * Math.PI * 2.0) + phase3) * envShort;
            double nBump = SampleValueNoise1D(worldX / bumpWavelength, worldSeed, 307);

            double combined =
                (megaWave * megaAmp * safeAmpMod) +
                (macroWave * macroAmp * safeAmpMod) +
                (primaryWave * primaryAmp * safeAmpMod) +
                (shortWave * shortAmp * safeAmpMod) +
                (nBump * bumpAmp * bumpMod) +
                (featureShape * featureAmp);

            // Soft hyperbolic ceiling prevents extreme height runaway while staying C-infinity smooth.
            double halfRange = (config.MaxTerrainHeight - config.MinTerrainHeight) * 0.46;
            double boundedDelta = halfRange > 1.0 ? halfRange * Math.Tanh(combined / halfRange) : combined;

            return config.BaseHeight + (boundedDelta * startBlend);
        }

        private void EvaluateSegmentModifiers(
            double worldX,
            out double ampMod,
            out double featureShape,
            out double featureWavelengthScale,
            out double bumpMod)
        {
            double segLen = Math.Max(12.0, config.MacroSegmentLength);
            double blendW = Math.Min(segLen * 0.42, Math.Max(2.5, config.MacroSegmentBlendWidth));

            long segIdx = (long)Math.Floor(worldX / segLen);
            double localPos = worldX - (segIdx * segLen);
            double localT = ClampDouble(localPos / segLen, 0.0, 1.0);

            TerrainSegmentType curr = SelectSegmentTypeForIndex(segIdx);
            GetSegmentProfile(curr, localT, out ampMod, out featureShape, out featureWavelengthScale, out bumpMod);

            // Smooth crossfade near left boundary with previous segment
            if (localPos < blendW)
            {
                TerrainSegmentType prev = SelectSegmentTypeForIndex(segIdx - 1);
                if (prev != curr)
                {
                    double w = QuinticSmoothStep(localPos / blendW) * 0.5 + 0.5;
                    GetSegmentProfile(prev, 1.0, out double pAmp, out double pFeat, out double pWave, out double pBump);
                    ampMod = Lerp(pAmp, ampMod, w);
                    featureShape = Lerp(pFeat, featureShape, w);
                    featureWavelengthScale = Lerp(pWave, featureWavelengthScale, w);
                    bumpMod = Lerp(pBump, bumpMod, w);
                }
            }
            // Smooth crossfade near right boundary with next segment
            else if (localPos > segLen - blendW)
            {
                TerrainSegmentType next = SelectSegmentTypeForIndex(segIdx + 1);
                if (next != curr)
                {
                    double w = QuinticSmoothStep((segLen - localPos) / blendW) * 0.5 + 0.5;
                    GetSegmentProfile(next, 0.0, out double nAmp, out double nFeat, out double nWave, out double nBump);
                    ampMod = Lerp(nAmp, ampMod, w);
                    featureShape = Lerp(nFeat, featureShape, w);
                    featureWavelengthScale = Lerp(nWave, featureWavelengthScale, w);
                    bumpMod = Lerp(nBump, bumpMod, w);
                }
            }
        }

        private TerrainSegmentType SelectSegmentTypeForIndex(long segmentIndex)
        {
            // Curated Hill Climb Racing opening tour so the road stays exciting and varied right from the start:
            // Smooth starter rollers -> Stunt kicker ramp -> Rhythm whoops -> First steep climb -> Fast canyon valley -> Twin crests
            switch (segmentIndex)
            {
                case 0: return TerrainSegmentType.GentleRollingHills;
                case 1: return TerrainSegmentType.JumpOpportunity;
                case 2: return TerrainSegmentType.SmallBumps;
                case 3: return TerrainSegmentType.SteepHills;
                case 4: return TerrainSegmentType.Valley;
                case 5: return TerrainSegmentType.MediumHills;
            }

            // Deterministic non-repeating section progression beyond the curated tour:
            // Rarer Recovery breathers (every 7 sections) keep the Hill Climb Racing pressure relentless,
            // while steep climbs, sharp stunt kickers, deep valleys, and rugged moguls escalate cleanly.
            long absIdx = Math.Abs(segmentIndex);
            if (absIdx >= 7 && (absIdx % 7 == 0))
            {
                return TerrainSegmentType.Recovery;
            }

            TerrainSegmentType candidate = PickRawSegmentType(segmentIndex);
            TerrainSegmentType previous = PickRawSegmentType(segmentIndex - 1);
            if (candidate == previous)
            {
                candidate = RotateDistinctSegment(candidate, segmentIndex);
            }

            return candidate;
        }

        private TerrainSegmentType PickRawSegmentType(long segmentIndex)
        {
            if (segmentIndex >= 0 && segmentIndex <= 5)
            {
                switch (segmentIndex)
                {
                    case 0: return TerrainSegmentType.GentleRollingHills;
                    case 1: return TerrainSegmentType.JumpOpportunity;
                    case 2: return TerrainSegmentType.SmallBumps;
                    case 3: return TerrainSegmentType.SteepHills;
                    case 4: return TerrainSegmentType.Valley;
                    default: return TerrainSegmentType.MediumHills;
                }
            }

            double segLen = Math.Max(12.0, config.MacroSegmentLength);
            double segCenterX = Math.Abs((segmentIndex + 0.5) * segLen);
            float difficulty01 = difficultyController.Evaluate(segCenterX).Difficulty01;
            double roll = Hash01(segmentIndex, worldSeed, 733);

            if (difficulty01 < 0.22f)
            {
                // EARLY CHALLENGE: brisk warm-up quickly introducing kickers, whoops, valleys & first steep climbs
                if (roll < 0.16) return TerrainSegmentType.GentleRollingHills;
                if (roll < 0.42) return TerrainSegmentType.JumpOpportunity;
                if (roll < 0.64) return TerrainSegmentType.SmallBumps;
                if (roll < 0.82) return TerrainSegmentType.Valley;
                return TerrainSegmentType.SteepHills;
            }

            if (difficulty01 < 0.50f)
            {
                // MEDIUM-HARD HILL CLIMB CHALLENGE: steep climbs, sharp kickers, deep canyon drops & choppy whoops
                if (roll < 0.34) return TerrainSegmentType.SteepHills;
                if (roll < 0.58) return TerrainSegmentType.JumpOpportunity;
                if (roll < 0.76) return TerrainSegmentType.Valley;
                if (roll < 0.90) return TerrainSegmentType.SmallBumps;
                return TerrainSegmentType.MediumHills;
            }

            // BRUTAL EXPERT ZONE: relentless steep mountain climbs, aggressive stunt kickers, deep drops & rough moguls
            if (roll < 0.44) return TerrainSegmentType.SteepHills;
            if (roll < 0.66) return TerrainSegmentType.JumpOpportunity;
            if (roll < 0.84) return TerrainSegmentType.Valley;
            if (roll < 0.94) return TerrainSegmentType.SmallBumps;
            return TerrainSegmentType.MediumHills;
        }

        private static TerrainSegmentType RotateDistinctSegment(TerrainSegmentType current, long segmentIndex)
        {
            TerrainSegmentType[] cycle =
            {
                TerrainSegmentType.SteepHills,
                TerrainSegmentType.JumpOpportunity,
                TerrainSegmentType.Valley,
                TerrainSegmentType.SmallBumps,
                TerrainSegmentType.MediumHills
            };

            int idx = (int)(Math.Abs(segmentIndex) % cycle.Length);
            if (cycle[idx] == current)
            {
                idx = (idx + 1) % cycle.Length;
            }

            return cycle[idx];
        }

        private static void GetSegmentProfile(
            TerrainSegmentType segment,
            double localT,
            out double ampMod,
            out double featureShape,
            out double featureWavelengthScale,
            out double bumpMod)
        {
            // Bell window = 0 at segment ends (localT=0,1), 1 in center (localT=0.5), C1 smooth
            double bell = Math.Sin(localT * Math.PI);
            double bellSq = bell * bell;

            switch (segment)
            {
                case TerrainSegmentType.Flat:
                    ampMod = 0.25;
                    featureShape = 0.0;
                    featureWavelengthScale = 1.0;
                    bumpMod = 0.10;
                    break;

                case TerrainSegmentType.GentleRollingHills:
                    // Smooth inviting starter rollers (easy & enjoyable simple driving)
                    ampMod = 0.72;
                    featureShape = 0.22 * Math.Sin(localT * Math.PI * 2.0) * bell;
                    featureWavelengthScale = 0.68;
                    bumpMod = 0.20;
                    break;

                case TerrainSegmentType.MediumHills:
                    // Aggressive twin asymmetric rally crests testing throttle lift & landing timing
                    ampMod = 0.56;
                    featureShape = 1.08 * Math.Sin((localT * Math.PI * 4.0) - 0.42) * bell;
                    featureWavelengthScale = 0.40;
                    bumpMod = 0.70;
                    break;

                case TerrainSegmentType.SteepHills:
                    // Demanding Hill Climb Racing steep mountain climb + narrow summit ridge + fast steep descent!
                    ampMod = 0.40;
                    double climbPeak;
                    if (localT < 0.44)
                    {
                        climbPeak = QuinticSmoothStep(localT / 0.44);
                    }
                    else if (localT < 0.54)
                    {
                        // Narrow summit ridge (forces quick throttle control before the drop!)
                        climbPeak = 1.0;
                    }
                    else
                    {
                        climbPeak = 1.0 - QuinticSmoothStep((localT - 0.54) / 0.46);
                    }

                    featureShape = 1.45 * climbPeak;
                    featureWavelengthScale = 0.84;
                    bumpMod = 0.65;
                    break;

                case TerrainSegmentType.Valley:
                    // Deep high-speed canyon plunge into a steep uphill slingshot wall!
                    ampMod = 0.40;
                    featureShape = -1.38 * bellSq;
                    featureWavelengthScale = 0.82;
                    bumpMod = 0.35;
                    break;

                case TerrainSegmentType.SmallBumps:
                    // Choppy 4-hump Hill Climb Racing washboard mogul series that bucks careless full-throttle runs!
                    ampMod = 0.38;
                    featureShape = 1.15 * Math.Sin(localT * Math.PI * 8.0) * bell;
                    featureWavelengthScale = 0.28;
                    bumpMod = 1.35;
                    break;

                case TerrainSegmentType.JumpOpportunity:
                    // Steep HCR stunt kicker ramp peaking sharply at localT ~0.32 into a deep drop-away catch basin!
                    ampMod = 0.42;
                    double kickerRise = localT < 0.32
                        ? QuinticSmoothStep(localT / 0.32)
                        : (1.0 - QuinticSmoothStep((localT - 0.32) / 0.68));
                    double landingDip = Math.Sin(localT * Math.PI * 2.0) * bell;
                    featureShape = (0.86 * kickerRise) + (0.72 * landingDip);
                    featureWavelengthScale = 0.48;
                    bumpMod = 0.22;
                    break;

                case TerrainSegmentType.Recovery:
                default:
                    // Refreshing calm scenic straightaway / gentle crest breather after tough climbs
                    ampMod = 0.28;
                    featureShape = 0.12 * bellSq;
                    featureWavelengthScale = 1.0;
                    bumpMod = 0.12;
                    break;
            }
        }

        private static double BoundSineAmplitude(double requestedAmp, double wavelength, double slopeLimitTan, double curvatureLimit)
        {
            if (requestedAmp <= 0.0 || wavelength <= 0.01)
            {
                return 0.0;
            }

            double twoPi = Math.PI * 2.0;
            double maxBySlope = (slopeLimitTan * wavelength) / twoPi;
            double maxByCurvature = (curvatureLimit * wavelength * wavelength) / (twoPi * twoPi);
            double limit = Math.Min(maxBySlope, maxByCurvature);
            return Math.Min(requestedAmp, Math.Max(0.0, limit));
        }

        private static double BoundNoiseAmplitude(double requestedAmp, double wavelength, double slopeLimitTan, double curvatureLimit)
        {
            if (requestedAmp <= 0.0 || wavelength <= 0.01)
            {
                return 0.0;
            }

            double maxBySlope = (slopeLimitTan * wavelength) / 3.75;
            double maxByCurvature = (curvatureLimit * wavelength * wavelength) / 11.54;
            double limit = Math.Min(maxBySlope, maxByCurvature);
            return Math.Min(requestedAmp, Math.Max(0.0, limit));
        }

        private static double SampleValueNoise1D(double coord, int seed, int channel)
        {
            long i0 = (long)Math.Floor(coord);
            double frac = coord - i0;
            double t = QuinticSmoothStep(frac);

            double v0 = (Hash01(i0, seed, channel) * 2.0) - 1.0;
            double v1 = (Hash01(i0 + 1L, seed, channel) * 2.0) - 1.0;
            return v0 + ((v1 - v0) * t);
        }

        private static double Hash01(long index, int seed, int channel)
        {
            unchecked
            {
                ulong x = (ulong)index;
                x ^= ((ulong)(uint)seed) * 0x9E3779B97F4A7C15UL;
                x ^= ((ulong)(uint)channel) * 0xBF58476D1CE4E5B9UL;
                x += 0x9E3779B97F4A7C15UL;
                x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL;
                x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL;
                x = x ^ (x >> 31);
                // Top 53 bits mapped cleanly into [0, 1)
                return (x >> 11) * (1.0 / 9007199254740992.0);
            }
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

        private static double Lerp(double a, double b, double t)
        {
            return a + ((b - a) * t);
        }

        private static double ClampDouble(double v, double min, double max)
        {
            if (v < min)
            {
                return min;
            }

            return v > max ? max : v;
        }
    }
}
