using System.Collections.Generic;
using HillRacing.Configuration;
using HillRacing.Environment.Parallax;
using UnityEngine;

namespace HillRacing.Environment.Clouds
{
    /// <summary>
    /// Manages pooled cartoon clouds with slow independent horizontal drift, subtle parallax,
    /// deterministic seed distribution, and seamless wrapping across dynamic zoom & aspect ratios.
    /// </summary>
    public sealed class CloudController : MonoBehaviour
    {
        private struct CloudInstance
        {
            public SpriteRenderer Renderer;
            public float BaseOffsetX;
            public float AltitudeOffsetY;
            public float SpeedMultiplier;
            public float Scale;
        }

        [SerializeField] private ParallaxLayer parallaxLayer;
        [SerializeField] private Transform cloudContainer;

        private readonly List<CloudInstance> clouds = new List<CloudInstance>(12);

        private EnvironmentConfig config;
        private float driftAccumulator;
        private float wrapSpan = 42f;
        private bool isInitialized;

        public int ActiveCloudCount => clouds.Count;

        public void ConfigureForTests(ParallaxLayer layer, Transform container)
        {
            parallaxLayer = layer;
            cloudContainer = container;
        }

        public void Initialize(EnvironmentConfig environmentConfig, Vector2 initialCameraPos, float orthographicSize, float aspectRatio)
        {
            config = environmentConfig;
            if (config == null)
            {
                return;
            }

            if (parallaxLayer == null)
            {
                parallaxLayer = GetComponent<ParallaxLayer>();
                if (parallaxLayer == null)
                {
                    parallaxLayer = gameObject.AddComponent<ParallaxLayer>();
                }
            }

            if (cloudContainer == null)
            {
                cloudContainer = transform;
            }

            parallaxLayer.Configure(config.CloudHorizontalParallax, config.CloudVerticalParallax, 0f, config.CloudDepthZ);
            driftAccumulator = 0f;
            EnsureCloudPool();
            isInitialized = true;
            UpdateClouds(initialCameraPos, orthographicSize, aspectRatio, 0f, isReset: true);
        }

        public void UpdateClouds(Vector2 cameraWorldPos, float orthographicSize, float aspectRatio, float deltaTime, bool isReset)
        {
            if (!isInitialized || config == null || parallaxLayer == null)
            {
                return;
            }

            if (isReset)
            {
                driftAccumulator = 0f;
                parallaxLayer.ResetReference(cameraWorldPos);
            }
            else
            {
                driftAccumulator += Mathf.Max(0f, deltaTime) * config.CloudDriftSpeed;
                parallaxLayer.ApplyCameraPosition(cameraWorldPos);
            }

            float halfWidth = Mathf.Max(6f, orthographicSize * Mathf.Max(1f, aspectRatio));
            wrapSpan = Mathf.Max(36f, (halfWidth * 2f) + 18f);
            float halfSpan = wrapSpan * 0.5f;
            float layerOriginX = parallaxLayer.transform.position.x;

            for (int i = 0; i < clouds.Count; i++)
            {
                CloudInstance c = clouds[i];
                if (c.Renderer == null)
                {
                    continue;
                }

                // Compute cloud local X and wrap cleanly around camera center so clouds never vanish abruptly.
                float rawLocalX = c.BaseOffsetX - (driftAccumulator * c.SpeedMultiplier);
                float relToCam = rawLocalX + layerOriginX - cameraWorldPos.x;
                float wrappedRel = WrapSymmetric(relToCam, halfSpan);
                float finalLocalX = (cameraWorldPos.x + wrappedRel) - layerOriginX;

                // Keep clouds gracefully in the upper sky band regardless of zoom.
                float altitude = Mathf.Lerp(config.CloudMinAltitudeOffset, config.CloudMaxAltitudeOffset, c.AltitudeOffsetY) * (orthographicSize / 5.5f);
                c.Renderer.transform.localPosition = new Vector3(finalLocalX, altitude, 0f);
                c.Renderer.transform.localScale = new Vector3(c.Scale, c.Scale, 1f);
            }
        }

        private void EnsureCloudPool()
        {
            int targetCount = Mathf.Max(0, config.CloudCount);
            Sprite[] sprites = config.CloudSprites;

            if (targetCount == 0 || sprites == null || sprites.Length == 0)
            {
                for (int i = 0; i < clouds.Count; i++)
                {
                    if (clouds[i].Renderer != null)
                    {
                        clouds[i].Renderer.gameObject.SetActive(false);
                    }
                }

                return;
            }

            while (clouds.Count < targetCount)
            {
                GameObject obj = new GameObject($"Cloud_{clouds.Count:00}");
                obj.transform.SetParent(cloudContainer, false);
                SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
                clouds.Add(new CloudInstance { Renderer = sr });
            }

            // Deterministic placement from environment seed (no UnityEngine.Random mutation)
            System.Random rng = new System.Random(config.EnvironmentSeed ^ 0x4C10D);
            string sortLayer = string.IsNullOrEmpty(config.CloudSortingLayerName) ? "Clouds" : config.CloudSortingLayerName;

            for (int i = 0; i < clouds.Count; i++)
            {
                CloudInstance item = clouds[i];
                bool active = i < targetCount;
                item.Renderer.gameObject.SetActive(active);
                if (!active)
                {
                    clouds[i] = item;
                    continue;
                }

                if (sprites != null && sprites.Length > 0)
                {
                    item.Renderer.sprite = sprites[i % sprites.Length];
                }

                item.Renderer.sortingLayerName = sortLayer;
                item.Renderer.sortingOrder = i % 4;
                item.Renderer.color = new Color(1f, 1f, 1f, 0.94f);

                float evenSlot = ((float)i / targetCount) - 0.5f;
                float jitter = (float)(rng.NextDouble() - 0.5) * (0.7f / targetCount);
                item.BaseOffsetX = (evenSlot + jitter) * 44f;
                item.AltitudeOffsetY = (float)rng.NextDouble();
                item.SpeedMultiplier = 0.72f + (float)(rng.NextDouble() * 0.58);
                item.Scale = Mathf.Lerp(config.CloudMinScale, config.CloudMaxScale, (float)rng.NextDouble());
                clouds[i] = item;
            }
        }

        public static float WrapSymmetric(float value, float halfSpan)
        {
            float span = halfSpan * 2f;
            if (span <= 0.001f)
            {
                return 0f;
            }

            float wrapped = ((value + halfSpan) % span + span) % span;
            return wrapped - halfSpan;
        }
    }
}
