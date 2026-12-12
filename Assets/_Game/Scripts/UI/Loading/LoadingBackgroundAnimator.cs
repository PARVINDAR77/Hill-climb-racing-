using System;
using HillRacing.Configuration;
using UnityEngine;

namespace HillRacing.UI.Loading
{
    [Serializable]
    public struct SeamlessScrollingLayer
    {
        public RectTransform tileA;
        public RectTransform tileB;
        public float tileWidth;
        public float speedMultiplier;
    }

    public sealed class LoadingBackgroundAnimator : MonoBehaviour
    {
        [Header("Clouds")]
        [SerializeField] private RectTransform[] cloudRects;
        [SerializeField] private float cloudWrapHalfWidth = 1450f;

        [Header("Seamless Parallax & Terrain Layers")]
        [SerializeField] private SeamlessScrollingLayer farMountains;
        [SerializeField] private SeamlessScrollingLayer nearMountains;
        [SerializeField] private SeamlessScrollingLayer nearHills;
        [SerializeField] private SeamlessScrollingLayer terrain;
        [SerializeField] private SeamlessScrollingLayer grass;

        [Header("Scrolling Props & Foreground")]
        [SerializeField] private RectTransform[] treeAndBushProps;
        [SerializeField] private RectTransform[] foregroundDecorations;
        [SerializeField] private float propWrapHalfWidth = 1450f;
        [SerializeField] private float propParallaxMultiplier = 0.55f;
        [SerializeField] private float foregroundParallaxMultiplier = 1.25f;

        [Header("Sun")]
        [SerializeField] private RectTransform sunRect;
        [SerializeField] private float sunRotationDegreesPerSecond = 4f;

        private float cloudSpeed = 28f;
        private float parallaxSpeed = 14f;
        private float groundScrollSpeed = 180f;
        private bool isAnimating;

        public float GroundScrollSpeed => groundScrollSpeed;

        public void Configure(LoadingScreenConfig config)
        {
            if (config != null)
            {
                cloudSpeed = config.CloudMovementSpeed;
                parallaxSpeed = config.ParallaxSpeed;
                groundScrollSpeed = config.GroundScrollSpeed;
            }

            AlignSeamlessPair(farMountains);
            AlignSeamlessPair(nearMountains);
            AlignSeamlessPair(nearHills);
            AlignSeamlessPair(terrain);
            AlignSeamlessPair(grass);
        }

        public void SetAnimating(bool animating)
        {
            isAnimating = animating;
        }

        private void Update()
        {
            if (!isAnimating)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f)
            {
                return;
            }

            if (dt > 0.1f)
            {
                dt = 0.1f;
            }

            TickClouds(dt);
            TickSun(dt);
            TickSeamlessLayer(farMountains, parallaxSpeed * farMountains.speedMultiplier * dt);
            TickSeamlessLayer(nearMountains, parallaxSpeed * nearMountains.speedMultiplier * dt);
            TickSeamlessLayer(nearHills, parallaxSpeed * nearHills.speedMultiplier * dt);
            TickSeamlessLayer(terrain, groundScrollSpeed * terrain.speedMultiplier * dt);
            TickSeamlessLayer(grass, groundScrollSpeed * grass.speedMultiplier * dt);
            TickWrappingRects(treeAndBushProps, groundScrollSpeed * propParallaxMultiplier * dt, propWrapHalfWidth);
            TickWrappingRects(foregroundDecorations, groundScrollSpeed * foregroundParallaxMultiplier * dt, propWrapHalfWidth);
        }

        private void TickClouds(float dt)
        {
            if (cloudRects == null)
            {
                return;
            }

            for (int i = 0; i < cloudRects.Length; i++)
            {
                RectTransform rect = cloudRects[i];
                if (rect == null)
                {
                    continue;
                }

                float speedFactor = 0.75f + (i % 3) * 0.25f;
                Vector2 pos = rect.anchoredPosition;
                pos.x -= cloudSpeed * speedFactor * dt;
                if (pos.x < -cloudWrapHalfWidth)
                {
                    pos.x += cloudWrapHalfWidth * 2f;
                }

                rect.anchoredPosition = pos;
            }
        }

        private void TickSun(float dt)
        {
            if (sunRect == null)
            {
                return;
            }

            sunRect.Rotate(0f, 0f, -sunRotationDegreesPerSecond * dt);
        }

        private static void AlignSeamlessPair(SeamlessScrollingLayer layer)
        {
            if (layer.tileA == null || layer.tileB == null || layer.tileWidth <= 0f)
            {
                return;
            }

            Vector2 posA = layer.tileA.anchoredPosition;
            layer.tileB.anchoredPosition = new Vector2(posA.x + layer.tileWidth, posA.y);
        }

        private static void TickSeamlessLayer(SeamlessScrollingLayer layer, float deltaX)
        {
            if (layer.tileA == null || layer.tileB == null || layer.tileWidth <= 0f || deltaX <= 0f)
            {
                return;
            }

            Vector2 posA = layer.tileA.anchoredPosition;
            Vector2 posB = layer.tileB.anchoredPosition;

            posA.x -= deltaX;
            posB.x -= deltaX;

            if (posA.x <= -layer.tileWidth)
            {
                posA.x = posB.x + layer.tileWidth;
            }

            if (posB.x <= -layer.tileWidth)
            {
                posB.x = posA.x + layer.tileWidth;
            }

            layer.tileA.anchoredPosition = posA;
            layer.tileB.anchoredPosition = posB;
        }

        private static void TickWrappingRects(RectTransform[] rects, float deltaX, float wrapHalfWidth)
        {
            if (rects == null || deltaX <= 0f)
            {
                return;
            }

            for (int i = 0; i < rects.Length; i++)
            {
                RectTransform rect = rects[i];
                if (rect == null)
                {
                    continue;
                }

                Vector2 pos = rect.anchoredPosition;
                pos.x -= deltaX;
                if (pos.x < -wrapHalfWidth)
                {
                    pos.x += wrapHalfWidth * 2f;
                }

                rect.anchoredPosition = pos;
            }
        }
    }
}
