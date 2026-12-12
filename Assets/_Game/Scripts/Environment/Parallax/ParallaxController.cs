using HillRacing.Configuration;
using UnityEngine;

namespace HillRacing.Environment.Parallax
{
    /// <summary>
    /// Coordinates sky full-viewport scaling and all repeating parallax scenery layers
    /// in strict lockstep with the final camera position and orthographic size.
    /// </summary>
    public sealed class ParallaxController : MonoBehaviour
    {
        [Header("Sky & Repeating Layers")]
        [SerializeField] private SpriteRenderer skyRenderer;
        [SerializeField] private BackgroundTileRepeater distantMountainsRepeater;
        [SerializeField] private BackgroundTileRepeater farHillsRepeater;
        [SerializeField] private BackgroundTileRepeater nearHillsRepeater;

        private EnvironmentConfig config;
        private bool isInitialized;

        public int TotalActiveBackgroundTiles
        {
            get
            {
                int total = skyRenderer != null && skyRenderer.gameObject.activeSelf ? 1 : 0;
                if (distantMountainsRepeater != null) total += distantMountainsRepeater.ActiveTileCount;
                if (farHillsRepeater != null) total += farHillsRepeater.ActiveTileCount;
                if (nearHillsRepeater != null) total += nearHillsRepeater.ActiveTileCount;
                return total;
            }
        }

        public BackgroundTileRepeater DistantMountainsRepeater => distantMountainsRepeater;
        public BackgroundTileRepeater FarHillsRepeater => farHillsRepeater;
        public BackgroundTileRepeater NearHillsRepeater => nearHillsRepeater;

        public void ConfigureForTests(
            SpriteRenderer sky,
            BackgroundTileRepeater mountains,
            BackgroundTileRepeater farHills,
            BackgroundTileRepeater nearHills)
        {
            skyRenderer = sky;
            distantMountainsRepeater = mountains;
            farHillsRepeater = farHills;
            nearHillsRepeater = nearHills;
        }

        public void Initialize(EnvironmentConfig environmentConfig, Vector2 initialCameraPos, float orthographicSize, float aspectRatio)
        {
            config = environmentConfig;
            if (config == null)
            {
                return;
            }

            if (skyRenderer != null)
            {
                skyRenderer.sprite = config.SkyGradientSprite;
                skyRenderer.color = config.SkyTint;
                skyRenderer.sortingLayerName = string.IsNullOrEmpty(config.SkySortingLayerName) ? "Sky" : config.SkySortingLayerName;
                skyRenderer.sortingOrder = config.SkySortingOrder;
            }

            distantMountainsRepeater?.Configure(distantMountainsRepeater.GetComponent<ParallaxLayer>(), distantMountainsRepeater.transform, config.DistantMountains);
            farHillsRepeater?.Configure(farHillsRepeater.GetComponent<ParallaxLayer>(), farHillsRepeater.transform, config.FarHills);
            nearHillsRepeater?.Configure(nearHillsRepeater.GetComponent<ParallaxLayer>(), nearHillsRepeater.transform, config.NearHills);

            isInitialized = true;
            UpdateParallax(initialCameraPos, orthographicSize, aspectRatio, isReset: true);
        }

        public void UpdateParallax(Vector2 cameraWorldPos, float orthographicSize, float aspectRatio, bool isReset)
        {
            if (!isInitialized || config == null)
            {
                return;
            }

            UpdateSkyCoverage(cameraWorldPos, orthographicSize, aspectRatio);
            distantMountainsRepeater?.UpdateTiles(cameraWorldPos, orthographicSize, aspectRatio, isReset);
            farHillsRepeater?.UpdateTiles(cameraWorldPos, orthographicSize, aspectRatio, isReset);
            nearHillsRepeater?.UpdateTiles(cameraWorldPos, orthographicSize, aspectRatio, isReset);
        }

        private void UpdateSkyCoverage(Vector2 cameraWorldPos, float orthographicSize, float aspectRatio)
        {
            if (skyRenderer == null)
            {
                return;
            }

            // Sky parallax is (0.0, 0.0): locked directly to camera position and scaled to cover 100% of screen.
            skyRenderer.transform.position = new Vector3(cameraWorldPos.x, cameraWorldPos.y, config.SkyDepthZ);

            float viewHeight = Mathf.Max(2f, orthographicSize * 2f) * 1.12f;
            float viewWidth = viewHeight * Mathf.Max(1f, aspectRatio) * 1.08f;

            Vector2 spriteSize = skyRenderer.sprite != null ? (Vector2)skyRenderer.sprite.bounds.size : new Vector2(10.24f, 10.24f);
            float scaleX = viewWidth / Mathf.Max(0.1f, spriteSize.x);
            float scaleY = viewHeight / Mathf.Max(0.1f, spriteSize.y);

            // Panoramic widescreen skies (e.g. 2048x1024) use aspect-preserving cover scale so circular suns,
            // Earthrise, auroras, and cavern arches never distort into stretched ovals on 16:9 or 21:9 screens.
            if (spriteSize.x > spriteSize.y * 1.15f)
            {
                float coverScale = Mathf.Max(scaleX, scaleY);
                skyRenderer.transform.localScale = new Vector3(coverScale, coverScale, 1f);
            }
            else
            {
                skyRenderer.transform.localScale = new Vector3(scaleX, scaleY, 1f);
            }
        }
    }
}
