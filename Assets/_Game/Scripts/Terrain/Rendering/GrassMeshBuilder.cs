using System;
using UnityEngine;

namespace HillRacing.Terrain.Rendering
{
    /// <summary>
    /// Builds a continuous normal-aligned grass ribbon mesh along the terrain surface.
    /// Uses adjacent boundary ghost points so endpoint normals match bit-for-bit across chunk seams,
    /// and clamps miter expansion to prevent spikes or self-intersections in tight curves.
    /// </summary>
    public static class GrassMeshBuilder
    {
        private const float MaxMiterScale = 1.45f;
        private const float MinMiterCosine = 0.55f;

        public static void BuildGrassMesh(
            Mesh targetMesh,
            TerrainMeshBuffers buffers,
            Vector2[] localSurfacePoints,
            int pointCount,
            Vector2 adjacentStartLocal,
            Vector2 adjacentEndLocal,
            double chunkStartX,
            float grassThickness,
            float grassTopOffset,
            float grassTextureTilingX)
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
                throw new ArgumentException("Grass mesh requires at least 2 valid surface points.", nameof(localSurfacePoints));
            }

            float thickness = Mathf.Max(0.05f, grassThickness);
            float topLift = Mathf.Max(0f, grassTopOffset);
            float tileX = Mathf.Max(0.05f, grassTextureTilingX);

            bool topologyChanged = buffers.PointCapacity != pointCount;
            buffers.EnsureCapacity(pointCount);

            double uIntegerOrigin = Math.Floor(chunkStartX * tileX);

            Vector3[] verts = buffers.Vertices;
            Vector2[] uvs = buffers.Uvs;

            for (int i = 0; i < pointCount; i++)
            {
                Vector2 curr = localSurfacePoints[i];
                Vector2 prev = i > 0 ? localSurfacePoints[i - 1] : adjacentStartLocal;
                Vector2 next = i < pointCount - 1 ? localSurfacePoints[i + 1] : adjacentEndLocal;

                ComputeClampedMiterNormal(prev, curr, next, out Vector2 miterNormal, out float miterScale);

                Vector2 topPos = curr + (miterNormal * (topLift * miterScale));
                Vector2 botPos = curr - (miterNormal * (thickness * miterScale));

                int topIdx = i * 2;
                int botIdx = topIdx + 1;

                verts[topIdx] = new Vector3(topPos.x, topPos.y, 0f);
                verts[botIdx] = new Vector3(botPos.x, botPos.y, 0f);

                double worldX = chunkStartX + curr.x;
                float u = (float)((worldX * tileX) - uIntegerOrigin);

                uvs[topIdx] = new Vector2(u, 1f);
                uvs[botIdx] = new Vector2(u, 0f);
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

        public static void ComputeClampedMiterNormal(
            Vector2 prev,
            Vector2 curr,
            Vector2 next,
            out Vector2 miterNormal,
            out float miterScale)
        {
            Vector2 nPrev = ComputeSegmentUpNormal(prev, curr);
            Vector2 nNext = ComputeSegmentUpNormal(curr, next);

            Vector2 sum = nPrev + nNext;
            if (sum.sqrMagnitude < 0.0001f)
            {
                miterNormal = Vector2.up;
                miterScale = 1f;
                return;
            }

            miterNormal = sum.normalized;
            float cosHalfAngle = Mathf.Max(MinMiterCosine, Vector2.Dot(miterNormal, nPrev));
            miterScale = Mathf.Clamp(1f / cosHalfAngle, 1f, MaxMiterScale);
        }

        private static Vector2 ComputeSegmentUpNormal(Vector2 a, Vector2 b)
        {
            Vector2 dir = b - a;
            float sqrLen = dir.sqrMagnitude;
            if (sqrLen < 0.000001f)
            {
                return Vector2.up;
            }

            float invLen = 1f / Mathf.Sqrt(sqrLen);
            // Left-hand perpendicular of rightward tangent (+x, dy) is (-dy, +x), pointing upward (+Y).
            Vector2 normal = new Vector2(-dir.y * invLen, dir.x * invLen);
            if (normal.y < 0f)
            {
                normal = -normal;
            }

            return normal;
        }
    }
}
