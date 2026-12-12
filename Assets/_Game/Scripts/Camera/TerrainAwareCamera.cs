using HillRacing.Configuration;
using HillRacing.Terrain.Queries;
using UnityEngine;

namespace HillRacing.Camera
{
    public readonly struct TerrainFramingHint
    {
        public bool HasTerrainData { get; }
        public float GroundHeightUnderVehicle { get; }
        public float HeightAboveGround { get; }
        public float VerticalFramingBias { get; }
        public float TerrainVariation01 { get; }

        public TerrainFramingHint(
            bool hasTerrainData,
            float groundHeightUnderVehicle,
            float heightAboveGround,
            float verticalFramingBias,
            float terrainVariation01)
        {
            HasTerrainData = hasTerrainData;
            GroundHeightUnderVehicle = groundHeightUnderVehicle;
            HeightAboveGround = heightAboveGround;
            VerticalFramingBias = verticalFramingBias;
            TerrainVariation01 = terrainVariation01;
        }

        public static TerrainFramingHint None => new TerrainFramingHint(false, 0f, 0f, 0f, 0f);
    }

    /// <summary>
    /// Integrates Phase 4 ITerrainQueryService into camera framing without triggering chunk creation.
    /// Samples terrain beneath and ahead of the vehicle to keep upcoming hills and landing valleys visible.
    /// </summary>
    public sealed class TerrainAwareCamera
    {
        public TerrainFramingHint Evaluate(
            ITerrainQueryService queryService,
            CameraConfig config,
            Vector2 vehicleWorldPos,
            float travelDirectionSign,
            bool isSustainedAirborne)
        {
            if (queryService == null || config == null)
            {
                return TerrainFramingHint.None;
            }

            // Use unloaded deterministic fallback so camera inspection NEVER forces chunk generation.
            if (!queryService.TryGetHeightAtX(vehicleWorldPos.x, out float groundUnderVehicle, allowUnloadedFallback: true))
            {
                return TerrainFramingHint.None;
            }

            float heightAboveGround = Mathf.Max(0f, vehicleWorldPos.y - groundUnderVehicle);
            float dir = travelDirectionSign < 0f ? -1f : 1f;
            int samples = Mathf.Max(1, config.TerrainSampleCount);
            float span = Mathf.Max(2f, config.TerrainLookAheadSpan);

            float minUpcomingY = groundUnderVehicle;
            float maxUpcomingY = groundUnderVehicle;
            float sumUpcomingY = 0f;
            int validCount = 0;

            for (int i = 1; i <= samples; i++)
            {
                float sampleX = vehicleWorldPos.x + (dir * (span * ((float)i / samples)));
                if (queryService.TryGetHeightAtX(sampleX, out float h, allowUnloadedFallback: true))
                {
                    minUpcomingY = Mathf.Min(minUpcomingY, h);
                    maxUpcomingY = Mathf.Max(maxUpcomingY, h);
                    sumUpcomingY += h;
                    validCount++;
                }
            }

            float avgUpcomingY = validCount > 0 ? sumUpcomingY / validCount : groundUnderVehicle;
            float elevationDelta = avgUpcomingY - groundUnderVehicle;
            float verticalRange = maxUpcomingY - minUpcomingY;

            // Gently nudge framing toward upcoming hill crests/valleys while preserving ground visibility in mid-air.
            float bias = elevationDelta * config.TerrainVerticalInfluence;
            if (isSustainedAirborne && heightAboveGround > 1.5f)
            {
                // Keep likely landing ground visible beneath airborne jumps instead of tracking purely into empty sky.
                float pullTowardLanding = -Mathf.Min(heightAboveGround * (1f - config.AirborneVerticalInfluence), config.MaxVerticalTerrainBias);
                bias += pullTowardLanding;
            }

            bias = Mathf.Clamp(bias, -config.MaxVerticalTerrainBias, config.MaxVerticalTerrainBias);

            // Large terrain variation or big height above ground contributes softly to zoom-out hint.
            float variation01 = Mathf.Clamp01((verticalRange - 1.5f) / 7.0f);

            return new TerrainFramingHint(
                hasTerrainData: true,
                groundHeightUnderVehicle: groundUnderVehicle,
                heightAboveGround: heightAboveGround,
                verticalFramingBias: bias,
                terrainVariation01: variation01);
        }
    }
}
