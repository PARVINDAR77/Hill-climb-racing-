using System;
using UnityEngine;

namespace HillRacing.Environment.Parallax
{
    /// <summary>
    /// Camera-relative parallax coordinate layer.
    /// Convention (consistent across all Phase 5 systems):
    /// - factor = 0.0: fixed relative to the camera (moves 100% with camera, e.g., Sky).
    /// - factor = 1.0: fixed in world space (moves 0% with camera, e.g., Playable Terrain).
    /// Layer world position = Anchor + (1 - factor) * (CameraPos - ReferenceCameraPos).
    /// Computes directly from displacement (never accumulates frame deltas) to guarantee zero drift.
    /// </summary>
    public sealed class ParallaxLayer : MonoBehaviour
    {
        [Header("Parallax Factors (0 = Camera-Locked, 1 = World-Space)")]
        [SerializeField] [Range(0f, 1f)] private float horizontalFactor = 0.25f;
        [SerializeField] [Range(0f, 1f)] private float verticalFactor = 0.10f;
        [SerializeField] private float verticalOffset = 0f;
        [SerializeField] private float depthZ = 5f;

        private Vector2 referenceCameraPos;
        private bool hasReference;

        public float HorizontalFactor => horizontalFactor;
        public float VerticalFactor => verticalFactor;
        public float VerticalOffset => verticalOffset;
        public float DepthZ => depthZ;
        public Vector2 ReferenceCameraPosition => referenceCameraPos;

        public void Configure(float horizFactor, float vertFactor, float yOffset, float zDepth)
        {
            horizontalFactor = Mathf.Clamp01(horizFactor);
            verticalFactor = Mathf.Clamp01(vertFactor);
            verticalOffset = yOffset;
            depthZ = zDepth;
        }

        public void ResetReference(Vector2 cameraPos)
        {
            referenceCameraPos = cameraPos;
            hasReference = true;
            ApplyCameraPosition(cameraPos);
        }

        public void ApplyCameraPosition(Vector2 cameraPos)
        {
            if (!hasReference)
            {
                referenceCameraPos = cameraPos;
                hasReference = true;
            }

            Vector3 nextPos = ComputeLayerWorldPosition(
                cameraPos,
                referenceCameraPos,
                horizontalFactor,
                verticalFactor,
                verticalOffset,
                depthZ);

            transform.position = nextPos;
        }

        public void ApplyWorldOriginShift(float deltaX)
        {
            referenceCameraPos.x -= deltaX;
            Vector3 p = transform.position;
            p.x -= deltaX;
            transform.position = p;
        }

        /// <summary>
        /// Pure deterministic parallax position helper (EditMode testable).
        /// </summary>
        public static Vector3 ComputeLayerWorldPosition(
            Vector2 cameraPos,
            Vector2 referenceCamPos,
            float horizFactor,
            float vertFactor,
            float baseYOffset,
            float zDepth)
        {
            float pX = Mathf.Clamp01(horizFactor);
            float pY = Mathf.Clamp01(vertFactor);

            float dx = cameraPos.x - referenceCamPos.x;
            float dy = cameraPos.y - referenceCamPos.y;

            float worldX = referenceCamPos.x + ((1f - pX) * dx);
            float worldY = referenceCamPos.y + baseYOffset + ((1f - pY) * dy);
            return new Vector3(worldX, worldY, zDepth);
        }

        /// <summary>
        /// Computes the inclusive integer tile index range [minIndex .. maxIndex] required
        /// to completely cover the camera viewport horizontally at any zoom, aspect ratio,
        /// forward/reverse coordinate, or camera teleport.
        /// </summary>
        public static void ComputeRequiredTileRange(
            float cameraWorldX,
            float layerWorldOriginX,
            float tileWorldWidth,
            float cameraHalfWidth,
            float extraMargin,
            out int minIndex,
            out int maxIndex)
        {
            float safeWidth = Mathf.Max(0.25f, tileWorldWidth);
            float localCamX = cameraWorldX - layerWorldOriginX;
            float leftEdge = localCamX - cameraHalfWidth - extraMargin;
            float rightEdge = localCamX + cameraHalfWidth + extraMargin;

            minIndex = (int)Math.Floor((leftEdge - (safeWidth * 0.5f)) / safeWidth);
            maxIndex = (int)Math.Ceiling((rightEdge + (safeWidth * 0.5f)) / safeWidth);
        }
    }
}
