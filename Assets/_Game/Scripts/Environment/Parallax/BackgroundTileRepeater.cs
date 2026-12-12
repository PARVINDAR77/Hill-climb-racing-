using System.Collections.Generic;
using HillRacing.Configuration;
using UnityEngine;

namespace HillRacing.Environment.Parallax
{
    /// <summary>
    /// Maintains seamless horizontal tile coverage for a repeating ParallaxLayer.
    /// Dynamically calculates the required tile window from live camera orthographic bounds,
    /// reuses SpriteRenderer tiles without runtime GC churn, and supports forward, reverse,
    /// dynamic zoom, multi-aspect screens, and camera reset teleports.
    /// </summary>
    public sealed class BackgroundTileRepeater : MonoBehaviour
    {
        [SerializeField] private ParallaxLayer parallaxLayer;
        [SerializeField] private Transform tilesContainer;

        private readonly Dictionary<int, SpriteRenderer> activeTiles = new Dictionary<int, SpriteRenderer>(8);
        private readonly Stack<SpriteRenderer> inactiveTiles = new Stack<SpriteRenderer>(8);
        private readonly List<int> recycleScratch = new List<int>(8);

        private ParallaxLayerSettings settings;
        private float tileWorldWidth = 20.48f;
        private bool isConfigured;

        public int ActiveTileCount => activeTiles.Count;
        public int PooledTileCount => inactiveTiles.Count;
        public float TileWorldWidth => tileWorldWidth;
        public ParallaxLayer Layer => parallaxLayer;

        public void Configure(ParallaxLayer layer, Transform container, ParallaxLayerSettings layerSettings)
        {
            parallaxLayer = layer;
            tilesContainer = container != null ? container : transform;
            settings = layerSettings;

            if (parallaxLayer != null)
            {
                parallaxLayer.Configure(
                    settings.horizontalParallax,
                    settings.verticalParallax,
                    settings.verticalOffset,
                    settings.depthZ);
            }

            float spriteWidth = settings.tileSprite != null ? settings.tileSprite.bounds.size.x : 20.48f;
            float scale = Mathf.Max(0.1f, settings.uniformScale);
            // Tiny 0.02 overlap avoids sub-pixel rounding hairlines between adjacent sprites at non-integer zooms.
            tileWorldWidth = Mathf.Max(1f, (spriteWidth * scale) - 0.02f);

            RecycleAllTiles();
            isConfigured = true;
        }

        public void UpdateTiles(Vector2 cameraWorldPos, float orthographicSize, float aspectRatio, bool isReset)
        {
            if (!isConfigured || parallaxLayer == null)
            {
                return;
            }

            if (isReset)
            {
                parallaxLayer.ResetReference(cameraWorldPos);
            }
            else
            {
                parallaxLayer.ApplyCameraPosition(cameraWorldPos);
            }

            float cameraHalfWidth = Mathf.Max(4f, orthographicSize * Mathf.Max(1f, aspectRatio));
            float margin = Mathf.Max(2f, tileWorldWidth * 0.25f);

            ParallaxLayer.ComputeRequiredTileRange(
                cameraWorldPos.x,
                parallaxLayer.transform.position.x,
                tileWorldWidth,
                cameraHalfWidth,
                margin,
                out int minIdx,
                out int maxIdx);

            // Recycle tiles outside required window
            recycleScratch.Clear();
            foreach (int idx in activeTiles.Keys)
            {
                if (idx < minIdx || idx > maxIdx)
                {
                    recycleScratch.Add(idx);
                }
            }

            for (int i = 0; i < recycleScratch.Count; i++)
            {
                int idx = recycleScratch[i];
                SpriteRenderer sr = activeTiles[idx];
                activeTiles.Remove(idx);
                if (sr != null)
                {
                    sr.gameObject.SetActive(false);
                    inactiveTiles.Push(sr);
                }
            }

            // Ensure every required tile index is present and cleanly aligned
            float scale = Mathf.Max(0.1f, settings.uniformScale);
            for (int idx = minIdx; idx <= maxIdx; idx++)
            {
                if (!activeTiles.TryGetValue(idx, out SpriteRenderer sr) || sr == null)
                {
                    sr = AcquireTile();
                    activeTiles[idx] = sr;
                }

                sr.transform.localPosition = new Vector3(idx * tileWorldWidth, 0f, 0f);
                sr.transform.localScale = new Vector3(scale, scale, 1f);
                if (!sr.gameObject.activeSelf)
                {
                    sr.gameObject.SetActive(true);
                }
            }
        }

        public void RecycleAllTiles()
        {
            foreach (SpriteRenderer sr in activeTiles.Values)
            {
                if (sr != null)
                {
                    sr.gameObject.SetActive(false);
                    inactiveTiles.Push(sr);
                }
            }

            activeTiles.Clear();
        }

        private SpriteRenderer AcquireTile()
        {
            while (inactiveTiles.Count > 0)
            {
                SpriteRenderer pooled = inactiveTiles.Pop();
                if (pooled != null)
                {
                    ApplySpriteVisuals(pooled);
                    return pooled;
                }
            }

            GameObject tileObj = new GameObject($"{settings.layerName}_Tile");
            tileObj.transform.SetParent(tilesContainer != null ? tilesContainer : transform, false);
            SpriteRenderer sr = tileObj.AddComponent<SpriteRenderer>();
            ApplySpriteVisuals(sr);
            return sr;
        }

        private void ApplySpriteVisuals(SpriteRenderer sr)
        {
            sr.sprite = settings.tileSprite;
            sr.color = settings.tint.a > 0f ? settings.tint : Color.white;
            sr.sortingLayerName = string.IsNullOrEmpty(settings.sortingLayerName) ? "FarBackground" : settings.sortingLayerName;
            sr.sortingOrder = settings.sortingOrder;
        }
    }
}
