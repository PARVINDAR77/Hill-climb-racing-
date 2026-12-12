using System;
using System.Collections.Generic;
using HillRacing.Camera;
using HillRacing.Configuration;
using UnityEngine;

namespace HillRacing.Terrain.Streaming
{
    /// <summary>
    /// Continuously streams terrain chunks ahead of and behind the physical vehicle transform.
    /// Uses player world position, vehicle velocity look-ahead, and camera visibility width so
    /// forward driving, high-speed jumps, and reverse driving never encounter terrain pop-in or gaps.
    /// </summary>
    public sealed class TerrainStreamingController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TerrainGenerator terrainGenerator;
        [SerializeField] private UnityEngine.Camera visibilityCamera;
        [SerializeField] private GameplayCameraController gameplayCamera;
        [SerializeField] private Transform trackedTarget;
        [SerializeField] private Rigidbody2D trackedRigidbody;

        [Header("Safety Buffers")]
        [SerializeField] [Range(0.25f, 3f)] private float velocityLookAheadSeconds = 1.25f;
        [SerializeField] [Range(0f, 30f)] private float fallbackCameraHalfWidth = 12f;

        private readonly List<int> recycleScratch = new List<int>(16);
        private readonly List<int> missingScratch = new List<int>(16);

        private int currentPlayerChunkIndex;
        private int activeMinChunkIndex;
        private int activeMaxChunkIndex;

        public int CurrentPlayerChunkIndex => currentPlayerChunkIndex;
        public int ActiveMinChunkIndex => activeMinChunkIndex;
        public int ActiveMaxChunkIndex => activeMaxChunkIndex;
        public Transform TrackedTarget => trackedTarget;

        public void Configure(
            TerrainGenerator generator,
            UnityEngine.Camera cam = null,
            Transform target = null,
            Rigidbody2D body = null,
            GameplayCameraController advancedCamera = null)
        {
            terrainGenerator = generator;
            visibilityCamera = cam;
            gameplayCamera = advancedCamera;
            trackedTarget = target;
            trackedRigidbody = body;
        }

        public void SetTrackedVehicle(Transform target, Rigidbody2D body = null)
        {
            trackedTarget = target;
            trackedRigidbody = body;
            if (terrainGenerator != null && terrainGenerator.IsInitialized && trackedTarget != null)
            {
                UpdateStreaming(allowBudgetLimit: false);
            }
        }

        private void Update()
        {
            if (terrainGenerator == null || !terrainGenerator.IsInitialized || trackedTarget == null)
            {
                return;
            }

            UpdateStreaming(allowBudgetLimit: true);
        }

        public void UpdateStreaming(bool allowBudgetLimit)
        {
            if (terrainGenerator == null || !terrainGenerator.IsInitialized || trackedTarget == null)
            {
                return;
            }

            TerrainConfig config = terrainGenerator.Config;
            if (config == null)
            {
                return;
            }

            double playerWorldX = trackedTarget.position.x + terrainGenerator.WorldOriginOffsetX;
            currentPlayerChunkIndex = terrainGenerator.GetChunkIndexAtX((float)playerWorldX);

            float cameraHalfWidth = ComputeCameraHalfWidth();
            float vx = trackedRigidbody != null ? trackedRigidbody.linearVelocity.x : 0f;
            float forwardLookAhead = vx > 0.5f ? vx * velocityLookAheadSeconds : 0f;
            float reverseLookAhead = vx < -0.5f ? -vx * velocityLookAheadSeconds : 0f;

            float requiredAheadDist = Mathf.Max(
                config.MinChunksAhead * config.ChunkLength,
                cameraHalfWidth + config.GenerationBufferDistance + forwardLookAhead);

            float requiredBehindDist = Mathf.Max(
                config.MinChunksBehind * config.ChunkLength,
                cameraHalfWidth + config.GenerationBufferDistance + reverseLookAhead);

            int minChunk = terrainGenerator.GetChunkIndexAtX((float)(playerWorldX - requiredBehindDist));
            int maxChunk = terrainGenerator.GetChunkIndexAtX((float)(playerWorldX + requiredAheadDist));

            // Always guarantee at least configured minimum chunk counts around playerChunk.
            minChunk = Math.Min(minChunk, currentPlayerChunkIndex - config.MinChunksBehind);
            maxChunk = Math.Max(maxChunk, currentPlayerChunkIndex + config.MinChunksAhead);

            activeMinChunkIndex = minChunk;
            activeMaxChunkIndex = maxChunk;

            // 1. Recycle distant chunks safely (never recycle chunks adjacent to or under the vehicle).
            recycleScratch.Clear();
            foreach (int chunkIndex in terrainGenerator.ActiveChunks.Keys)
            {
                bool insideWindow = chunkIndex >= minChunk && chunkIndex <= maxChunk;
                bool nearVehicle = Math.Abs(chunkIndex - currentPlayerChunkIndex) <= 1;
                if (!insideWindow && !nearVehicle)
                {
                    recycleScratch.Add(chunkIndex);
                }
            }

            for (int i = 0; i < recycleScratch.Count; i++)
            {
                terrainGenerator.RecycleChunk(recycleScratch[i]);
            }

            // 2. Collect missing chunks within [minChunk .. maxChunk].
            missingScratch.Clear();
            for (int idx = minChunk; idx <= maxChunk; idx++)
            {
                if (!terrainGenerator.ActiveChunks.ContainsKey(idx))
                {
                    missingScratch.Add(idx);
                }
            }

            if (missingScratch.Count == 0)
            {
                return;
            }

            // Sort missing chunks by distance to player so immediate chunks always build first.
            int anchorChunk = currentPlayerChunkIndex;
            missingScratch.Sort((a, b) => Math.Abs(a - anchorChunk).CompareTo(Math.Abs(b - anchorChunk)));

            int generatedNonUrgent = 0;
            int frameBudget = Math.Max(1, config.MaxChunksPerFrame);

            for (int i = 0; i < missingScratch.Count; i++)
            {
                int targetChunk = missingScratch[i];
                bool isUrgent = Math.Abs(targetChunk - anchorChunk) <= 2;

                if (allowBudgetLimit && !isUrgent && generatedNonUrgent >= frameBudget)
                {
                    break;
                }

                terrainGenerator.EnsureChunkActive(targetChunk);
                if (!isUrgent)
                {
                    generatedNonUrgent++;
                }
            }
        }

        private float ComputeCameraHalfWidth()
        {
            float maxZoom = gameplayCamera != null ? gameplayCamera.MaxConfiguredOrthographicSize : 0f;
            float lookAheadMargin = gameplayCamera != null ? gameplayCamera.MaxConfiguredLookAhead : 0f;

            if (visibilityCamera != null && visibilityCamera.orthographic)
            {
                float ortho = Mathf.Max(visibilityCamera.orthographicSize, maxZoom);
                // Ensure ultrawide 21:9 aspect ratios are safely covered even before first resize.
                float aspect = Mathf.Max(1.33f, visibilityCamera.aspect);
                return Mathf.Max(4f, (ortho * aspect) + lookAheadMargin);
            }

            return Mathf.Max(fallbackCameraHalfWidth, (maxZoom * (21f / 9f)) + lookAheadMargin);
        }

        private void OnDrawGizmosSelected()
        {
            if (terrainGenerator == null || terrainGenerator.Config == null)
            {
                return;
            }

            float chunkLen = terrainGenerator.Config.ChunkLength;
            float leftX = (float)((activeMinChunkIndex * (double)chunkLen) - terrainGenerator.WorldOriginOffsetX);
            float rightX = (float)(((activeMaxChunkIndex + 1) * (double)chunkLen) - terrainGenerator.WorldOriginOffsetX);

            Gizmos.color = new Color(1f, 0.7f, 0.1f, 0.85f);
            Gizmos.DrawLine(new Vector3(leftX, -8f, 0f), new Vector3(leftX, 12f, 0f));
            Gizmos.DrawLine(new Vector3(rightX, -8f, 0f), new Vector3(rightX, 12f, 0f));
        }
    }
}
