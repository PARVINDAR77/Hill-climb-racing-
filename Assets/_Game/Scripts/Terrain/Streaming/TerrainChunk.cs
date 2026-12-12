using System;
using HillRacing.Configuration;
using HillRacing.Terrain.Collision;
using HillRacing.Terrain.Generation;
using HillRacing.Terrain.Rendering;
using UnityEngine;

namespace HillRacing.Terrain.Streaming
{
    /// <summary>
    /// Reusable pooled countryside terrain chunk.
    /// Owns reusable SoilMesh, GrassMesh, and EdgeCollider2D built from one
    /// authoritative surface sample array, and disposes native Mesh instances cleanly on destroy.
    /// </summary>
    public sealed class TerrainChunk : MonoBehaviour
    {
        [Header("Chunk Subcomponents")]
        [SerializeField] private MeshFilter soilMeshFilter;
        [SerializeField] private MeshRenderer soilMeshRenderer;
        [SerializeField] private MeshFilter grassMeshFilter;
        [SerializeField] private MeshRenderer grassMeshRenderer;
        [SerializeField] private EdgeCollider2D groundCollider;

        private readonly TerrainMeshBuffers soilBuffers = new TerrainMeshBuffers();
        private readonly TerrainMeshBuffers grassBuffers = new TerrainMeshBuffers();

        private Mesh soilMesh;
        private Mesh grassMesh;
        private Vector2[] surfacePoints;
        private Vector2[] colliderPointBuffer;
        private Vector2 adjacentStartLocal;
        private Vector2 adjacentEndLocal;
        private int sampleCount;
        private double startWorldX;
        private double endWorldX;
        private float chunkLength;

        public int ChunkIndex { get; private set; } = int.MinValue;
        public double StartWorldX => startWorldX;
        public double EndWorldX => endWorldX;
        public float ChunkLength => chunkLength;
        public bool IsGenerated { get; private set; }
        public bool IsActiveChunk => gameObject.activeSelf && IsGenerated;
        public int SampleCount => sampleCount;
        public int SoilVertexCount => soilMesh != null ? soilMesh.vertexCount : 0;
        public int GrassVertexCount => grassMesh != null ? grassMesh.vertexCount : 0;
        public int TotalVertexCount => SoilVertexCount + GrassVertexCount;
        public int ColliderPointCount { get; private set; }
        public Vector2[] SurfacePointsLocal => surfacePoints;
        public Vector2 AdjacentStartLocal => adjacentStartLocal;
        public Vector2 AdjacentEndLocal => adjacentEndLocal;
        public EdgeCollider2D GroundCollider => groundCollider;
        public Mesh SoilMesh => soilMesh;
        public Mesh GrassMesh => grassMesh;

        public void ConfigureForTests(
            MeshFilter soilFilter,
            MeshRenderer soilRenderer,
            MeshFilter grassFilter,
            MeshRenderer grassRenderer,
            EdgeCollider2D collider)
        {
            soilMeshFilter = soilFilter;
            soilMeshRenderer = soilRenderer;
            grassMeshFilter = grassFilter;
            grassMeshRenderer = grassRenderer;
            groundCollider = collider;
        }

        private void Awake()
        {
            EnsureMeshesAllocated();
        }

        private void OnDestroy()
        {
            DestroyMeshSafe(ref soilMesh);
            DestroyMeshSafe(ref grassMesh);
        }

        public void Build(
            int index,
            TerrainHeightGenerator heightGenerator,
            TerrainConfig config,
            double worldOriginOffsetX = 0.0)
        {
            if (heightGenerator == null)
            {
                throw new ArgumentNullException(nameof(heightGenerator));
            }

            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            EnsureMeshesAllocated();

            ChunkIndex = index;
            chunkLength = config.ChunkLength;
            startWorldX = heightGenerator.GetChunkStartX(index);
            endWorldX = heightGenerator.GetChunkEndX(index);

            int requiredPoints = heightGenerator.StepsPerChunk + 1;
            if (surfacePoints == null || surfacePoints.Length != requiredPoints)
            {
                surfacePoints = new Vector2[requiredPoints];
            }

            sampleCount = requiredPoints;

            // Keep chunk deactivated while rebuilding meshes & collider so vehicles never hit partial geometry.
            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }

            // Logical world coordinates stay decoupled from local transform position (floating-origin ready).
            transform.position = new Vector3((float)(startWorldX - worldOriginOffsetX), 0f, 0f);
            transform.rotation = Quaternion.identity;
            transform.localScale = Vector3.one;
            gameObject.name = $"TerrainChunk_{index}";

            heightGenerator.SampleChunkLocalPoints(
                index,
                surfacePoints,
                out adjacentStartLocal,
                out adjacentEndLocal);

            TerrainMeshBuilder.BuildSoilMesh(
                soilMesh,
                soilBuffers,
                surfacePoints,
                sampleCount,
                startWorldX,
                config.BaseHeight,
                config.GroundDepth,
                config.SoilTextureTiling);

            GrassMeshBuilder.BuildGrassMesh(
                grassMesh,
                grassBuffers,
                surfacePoints,
                sampleCount,
                adjacentStartLocal,
                adjacentEndLocal,
                startWorldX,
                config.GrassThickness,
                config.GrassTopOffset,
                config.GrassTextureTilingX);

            ApplyVisualSettings(config);

            if (groundCollider != null)
            {
                ColliderPointCount = TerrainColliderBuilder.ApplyToCollider(
                    groundCollider,
                    surfacePoints,
                    sampleCount,
                    adjacentStartLocal,
                    adjacentEndLocal,
                    config,
                    ref colliderPointBuffer);
            }
            else
            {
                ColliderPointCount = 0;
            }

            IsGenerated = true;
            gameObject.SetActive(true);
        }

        public void ResetForPool()
        {
            IsGenerated = false;
            ChunkIndex = int.MinValue;
            ColliderPointCount = 0;
            TerrainColliderBuilder.ClearCollider(groundCollider);

            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }

            gameObject.name = "TerrainChunk_Pooled";
        }

        public void ApplyWorldOriginShift(double deltaX)
        {
            Vector3 pos = transform.position;
            pos.x -= (float)deltaX;
            transform.position = pos;
        }

        /// <summary>
        /// Samples exact linearly interpolated surface height, slope, and upward unit normal
        /// from this chunk's authoritative line segments (matching EdgeCollider2D 1:1).
        /// </summary>
        public bool TrySampleSurface(double worldX, out float height, out float slope, out Vector2 normal)
        {
            if (!IsGenerated || surfacePoints == null || sampleCount < 2)
            {
                height = 0f;
                slope = 0f;
                normal = Vector2.up;
                return false;
            }

            double localX = worldX - startWorldX;
            if (localX < -0.0005 || localX > chunkLength + 0.0005)
            {
                height = 0f;
                slope = 0f;
                normal = Vector2.up;
                return false;
            }

            double clampedLocalX = Math.Max(0.0, Math.Min(chunkLength, localX));
            double exactStep = chunkLength / (sampleCount - 1);
            int idx = (int)Math.Floor(clampedLocalX / exactStep);
            if (idx >= sampleCount - 1)
            {
                idx = sampleCount - 2;
            }
            else if (idx < 0)
            {
                idx = 0;
            }

            Vector2 a = surfacePoints[idx];
            Vector2 b = surfacePoints[idx + 1];
            float dx = b.x - a.x;
            float t = dx > 0.00001f ? Mathf.Clamp01(((float)clampedLocalX - a.x) / dx) : 0f;

            height = Mathf.Lerp(a.y, b.y, t);
            slope = dx > 0.00001f ? (b.y - a.y) / dx : 0f;
            normal = new Vector2(-slope, 1f).normalized;
            return true;
        }

        private void EnsureMeshesAllocated()
        {
            if (soilMesh == null)
            {
                soilMesh = new Mesh { name = "TerrainSoilMesh" };
                soilMesh.MarkDynamic();
            }

            if (grassMesh == null)
            {
                grassMesh = new Mesh { name = "TerrainGrassMesh" };
                grassMesh.MarkDynamic();
            }

            if (soilMeshFilter != null && soilMeshFilter.sharedMesh != soilMesh)
            {
                soilMeshFilter.sharedMesh = soilMesh;
            }

            if (grassMeshFilter != null && grassMeshFilter.sharedMesh != grassMesh)
            {
                grassMeshFilter.sharedMesh = grassMesh;
            }
        }

        private void ApplyVisualSettings(TerrainConfig config)
        {
            if (soilMeshRenderer != null)
            {
                if (config.SoilMaterial != null && soilMeshRenderer.sharedMaterial != config.SoilMaterial)
                {
                    soilMeshRenderer.sharedMaterial = config.SoilMaterial;
                }

                soilMeshRenderer.sortingLayerName = config.TerrainSortingLayerName;
                soilMeshRenderer.sortingOrder = config.SoilSortingOrder;
            }

            if (grassMeshRenderer != null)
            {
                if (config.GrassMaterial != null && grassMeshRenderer.sharedMaterial != config.GrassMaterial)
                {
                    grassMeshRenderer.sharedMaterial = config.GrassMaterial;
                }

                grassMeshRenderer.sortingLayerName = config.TerrainSortingLayerName;
                grassMeshRenderer.sortingOrder = config.GrassSortingOrder;
            }
        }

        private static void DestroyMeshSafe(ref Mesh mesh)
        {
            if (mesh == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(mesh);
            }
            else
            {
                DestroyImmediate(mesh);
            }

            mesh = null;
        }
    }
}
