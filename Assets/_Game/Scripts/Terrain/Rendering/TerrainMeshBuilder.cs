using System;
using UnityEngine;

namespace HillRacing.Terrain.Rendering
{
    public sealed class TerrainMeshBuffers
    {
        public Vector3[] Vertices;
        public Vector2[] Uvs;
        public int[] Triangles;
        public int PointCapacity;

        public void EnsureCapacity(int pointCount)
        {
            if (pointCount < 2)
            {
                return;
            }

            if (PointCapacity == pointCount && Vertices != null && Uvs != null && Triangles != null)
            {
                return;
            }

            PointCapacity = pointCount;
            Vertices = new Vector3[pointCount * 2];
            Uvs = new Vector2[pointCount * 2];
            Triangles = new int[(pointCount - 1) * 6];
            BuildStripIndices(pointCount, Triangles);
        }

        private static void BuildStripIndices(int pointCount, int[] triangles)
        {
            int t = 0;
            for (int i = 0; i < pointCount - 1; i++)
            {
                int topL = i * 2;
                int botL = topL + 1;
                int topR = topL + 2;
                int botR = topL + 3;

                // Front-facing CW winding for 2D orthographic camera looking along +Z.
                triangles[t++] = topL;
                triangles[t++] = topR;
                triangles[t++] = botL;

                triangles[t++] = topR;
                triangles[t++] = botR;
                triangles[t++] = botL;
            }
        }
    }

    /// <summary>
    /// Builds reusable filled countryside soil meshes beneath authoritative terrain surface samples.
    /// Uses integer-shifted world-space UVs so textures tile seamlessly across chunk boundaries
    /// without floating-point precision degradation at large world distances.
    /// </summary>
    public static class TerrainMeshBuilder
    {
        public static void BuildSoilMesh(
            Mesh targetMesh,
            TerrainMeshBuffers buffers,
            Vector2[] localSurfacePoints,
            int pointCount,
            double chunkStartX,
            float baseHeight,
            float groundDepth,
            Vector2 textureTiling)
        {
            if (targetMesh == null)
            {
                throw new ArgumentNullException(nameof(targetMesh));
            }

            if (buffers == null)
            {
                throw new ArgumentNullException(nameof(buffers));
            }

            if (localSurfacePoints == null || pointCount < 2 || pointCount > localSurfacePoints.Length)
            {
                throw new ArgumentException("Soil mesh requires at least 2 valid surface points.", nameof(localSurfacePoints));
            }

            float safeDepth = Mathf.Max(1f, groundDepth);
            float tileX = Mathf.Max(0.01f, textureTiling.x);
            float tileY = Mathf.Max(0.01f, textureTiling.y);

            bool topologyChanged = buffers.PointCapacity != pointCount;
            buffers.EnsureCapacity(pointCount);

            // Subtract integer tile origin per chunk so UV floats remain small and crisp at high X
            // while remaining 100% phase-continuous across adjacent chunk boundaries.
            double uIntegerOrigin = Math.Floor(chunkStartX * tileX);

            Vector3[] verts = buffers.Vertices;
            Vector2[] uvs = buffers.Uvs;

            for (int i = 0; i < pointCount; i++)
            {
                Vector2 p = localSurfacePoints[i];
                float bottomY = p.y - safeDepth;

                int topIdx = i * 2;
                int botIdx = topIdx + 1;

                verts[topIdx] = new Vector3(p.x, p.y, 0f);
                verts[botIdx] = new Vector3(p.x, bottomY, 0f);

                double worldX = chunkStartX + p.x;
                float u = (float)((worldX * tileX) - uIntegerOrigin);
                float vTop = (p.y - baseHeight) * tileY;
                float vBot = (bottomY - baseHeight) * tileY;

                uvs[topIdx] = new Vector2(u, vTop);
                uvs[botIdx] = new Vector2(u, vBot);
            }

            if (topologyChanged)
            {
                targetMesh.Clear();
            }

            targetMesh.vertices = verts;
            targetMesh.uv = uvs;

            if (topologyChanged || targetMesh.subMeshCount == 0 || targetMesh.GetIndexCount(0) != (uint)buffers.Triangles.Length)
            {
                targetMesh.triangles = buffers.Triangles;
            }

            targetMesh.RecalculateBounds();
        }
    }
}
