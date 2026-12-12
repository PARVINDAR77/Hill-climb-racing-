using System;
using System.Collections.Generic;
using HillRacing.Configuration;
using UnityEngine;

namespace HillRacing.Terrain.Collision
{
    /// <summary>
    /// Builds EdgeCollider2D geometry directly from authoritative terrain surface points
    /// and configures adjacent start/end ghost points so Box2D computes smooth normals
    /// across chunk boundaries without wheel-snagging impulses.
    /// </summary>
    public static class TerrainColliderBuilder
    {
        public static Vector2[] BuildColliderPoints(
            Vector2[] localSurfacePoints,
            int pointCount,
            float simplificationTolerance = 0f,
            Vector2[] reusableExactBuffer = null)
        {
            if (localSurfacePoints == null || pointCount < 2 || pointCount > localSurfacePoints.Length)
            {
                throw new ArgumentException("Collider requires at least 2 valid surface points.", nameof(localSurfacePoints));
            }

            if (simplificationTolerance <= 0.0001f || pointCount <= 2)
            {
                Vector2[] result = (reusableExactBuffer != null && reusableExactBuffer.Length == pointCount)
                    ? reusableExactBuffer
                    : new Vector2[pointCount];

                Array.Copy(localSurfacePoints, 0, result, 0, pointCount);
                return result;
            }

            List<Vector2> simplified = new List<Vector2>(pointCount);
            simplified.Add(localSurfacePoints[0]);

            int anchorIndex = 0;
            for (int i = 1; i < pointCount - 1; i++)
            {
                float deviation = PerpendicularDistance(
                    localSurfacePoints[i],
                    localSurfacePoints[anchorIndex],
                    localSurfacePoints[i + 1]);

                if (deviation >= simplificationTolerance)
                {
                    simplified.Add(localSurfacePoints[i]);
                    anchorIndex = i;
                }
            }

            // Always preserve exact final chunk boundary point.
            simplified.Add(localSurfacePoints[pointCount - 1]);
            return simplified.ToArray();
        }

        public static int ApplyToCollider(
            EdgeCollider2D edgeCollider,
            Vector2[] localSurfacePoints,
            int pointCount,
            Vector2 adjacentStartLocal,
            Vector2 adjacentEndLocal,
            TerrainConfig config,
            ref Vector2[] reusablePointBuffer)
        {
            if (edgeCollider == null)
            {
                throw new ArgumentNullException(nameof(edgeCollider));
            }

            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            Vector2[] colliderPoints = BuildColliderPoints(
                localSurfacePoints,
                pointCount,
                config.ColliderSimplificationTolerance,
                reusablePointBuffer);

            if (config.ColliderSimplificationTolerance <= 0.0001f)
            {
                reusablePointBuffer = colliderPoints;
            }

            edgeCollider.gameObject.layer = config.GroundLayer;
            edgeCollider.isTrigger = false;
            edgeCollider.edgeRadius = config.ColliderEdgeRadius;
            if (config.GroundPhysicsMaterial != null)
            {
                edgeCollider.sharedMaterial = config.GroundPhysicsMaterial;
            }

            edgeCollider.points = colliderPoints;
            edgeCollider.useAdjacentStartPoint = true;
            edgeCollider.adjacentStartPoint = adjacentStartLocal;
            edgeCollider.useAdjacentEndPoint = true;
            edgeCollider.adjacentEndPoint = adjacentEndLocal;
            edgeCollider.enabled = true;

            return colliderPoints.Length;
        }

        public static void ClearCollider(EdgeCollider2D edgeCollider)
        {
            if (edgeCollider == null)
            {
                return;
            }

            edgeCollider.enabled = false;
            edgeCollider.useAdjacentStartPoint = false;
            edgeCollider.useAdjacentEndPoint = false;
        }

        private static float PerpendicularDistance(Vector2 point, Vector2 lineStart, Vector2 lineEnd)
        {
            Vector2 seg = lineEnd - lineStart;
            float sqrLen = seg.sqrMagnitude;
            if (sqrLen < 0.000001f)
            {
                return Vector2.Distance(point, lineStart);
            }

            float area2 = Mathf.Abs(((lineEnd.y - lineStart.y) * point.x) -
                                    ((lineEnd.x - lineStart.x) * point.y) +
                                    (lineEnd.x * lineStart.y) -
                                    (lineEnd.y * lineStart.x));

            return area2 / Mathf.Sqrt(sqrLen);
        }
    }
}
