using System.Text;
using HillRacing.Terrain.Generation;
using HillRacing.Terrain.Queries;
using HillRacing.Terrain.Streaming;
using TMPro;
using UnityEngine;

namespace HillRacing.UI.Controls
{
    /// <summary>
    /// Optional development terrain telemetry overlay.
    /// Displays seed, player world position, chunk counts, terrain height/slope/difficulty,
    /// mesh/collider counts, and generation timing with throttled zero-GC StringBuilder updates.
    /// </summary>
    public sealed class TerrainDebugOverlay : MonoBehaviour
    {
        [SerializeField] private TMP_Text telemetryText;
        [SerializeField] private TerrainGenerator terrainGenerator;
        [SerializeField] private TerrainStreamingController streamingController;
        [SerializeField] private Transform trackedTarget;
        [SerializeField] [Range(0.05f, 0.5f)] private float refreshIntervalSeconds = 0.1f;

        private readonly StringBuilder builder = new StringBuilder(512);
        private float refreshTimer;

        public void SetTargets(
            TerrainGenerator generator,
            TerrainStreamingController streaming,
            Transform target)
        {
            terrainGenerator = generator;
            streamingController = streaming;
            trackedTarget = target;
            refreshTimer = refreshIntervalSeconds;
        }

        private void Update()
        {
            if (telemetryText == null || terrainGenerator == null || !terrainGenerator.IsInitialized)
            {
                return;
            }

            refreshTimer += Time.unscaledDeltaTime;
            if (refreshTimer < refreshIntervalSeconds)
            {
                return;
            }

            refreshTimer = 0f;
            RebuildTelemetry();
        }

        private void RebuildTelemetry()
        {
            float worldX = trackedTarget != null
                ? (float)(trackedTarget.position.x + terrainGenerator.WorldOriginOffsetX)
                : 0f;
            int chunkIdx = streamingController != null
                ? streamingController.CurrentPlayerChunkIndex
                : terrainGenerator.GetChunkIndexAtX(worldX);

            terrainGenerator.GetActiveGeometryStats(out int totalVerts, out int totalColliderPts);

            TerrainQueryService query = terrainGenerator.QueryService;
            TerrainSurfaceSample surface = TerrainSurfaceSample.Invalid;
            TerrainDifficultySample difficulty = default;

            if (query != null)
            {
                query.TryGetSurfaceSampleAtX(worldX, out surface, allowUnloadedFallback: true);
                difficulty = query.EvaluateDifficultyAtX(worldX);
            }

            builder.Clear();
            builder.Append("DEV TERRAIN TELEMETRY\n");
            builder.Append("Seed: ").Append(terrainGenerator.ActiveSeed)
                .Append(" | X: ").Append(worldX.ToString("F1")).Append(" m\n");
            builder.Append("Chunk: ").Append(chunkIdx)
                .Append(" | Active: ").Append(terrainGenerator.ActiveChunkCount)
                .Append(" | Pool: ").Append(terrainGenerator.PooledChunkCount).Append("\n");
            builder.Append("Height: ").Append(surface.Height.ToString("F2"))
                .Append(" | Slope: ").Append(surface.SlopeDegrees.ToString("F1")).Append(" deg\n");
            builder.Append("Diff: ").Append((difficulty.Difficulty01 * 100f).ToString("F0"))
                .Append("% (").Append(difficulty.Tier).Append(")\n");
            builder.Append("Verts: ").Append(totalVerts)
                .Append(" | ColPts: ").Append(totalColliderPts).Append("\n");
            builder.Append("GenMs: ").Append(terrainGenerator.LastGenerationMs.ToString("F2"))
                .Append(" | Max: ").Append(terrainGenerator.MaxGenerationMs.ToString("F2"));

            telemetryText.text = builder.ToString();
        }
    }
}
