using System;
using UnityEngine;

namespace HillRacing.Configuration
{
    [Serializable]
    public struct ParallaxLayerSettings
    {
        public string layerName;
        public Sprite tileSprite;
        [Range(0f, 1f)] public float horizontalParallax;
        [Range(0f, 1f)] public float verticalParallax;
        public float verticalOffset;
        public float depthZ;
        [Min(0.1f)] public float uniformScale;
        public string sortingLayerName;
        public int sortingOrder;
        public Color tint;
    }

    [CreateAssetMenu(fileName = "Environment_Config", menuName = "Hill Racing/Environment/Environment Config")]
    public sealed class EnvironmentConfig : ScriptableObject
    {
        [Header("Identification")]
        [SerializeField] private string environmentId = "countryside_default";
        [SerializeField] private string displayName = "Countryside";
        [SerializeField] private int environmentSeed = 50501;

        [Header("Sky")]
        [SerializeField] private Sprite skyGradientSprite;
        [SerializeField] private Color skyTint = Color.white;
        [SerializeField] private Color cameraFallbackSkyColor = new Color(0.439f, 0.749f, 0.918f, 1f);
        [SerializeField] private float skyDepthZ = 10f;
        [SerializeField] private string skySortingLayerName = "Sky";
        [SerializeField] private int skySortingOrder = 0;

        [Header("Clouds")]
        [SerializeField] private Sprite[] cloudSprites;
        [SerializeField] [Range(0, 16)] private int cloudCount = 7;
        [SerializeField] [Range(0f, 3f)] private float cloudDriftSpeed = 0.45f;
        [SerializeField] [Range(0f, 1f)] private float cloudHorizontalParallax = 0.05f;
        [SerializeField] [Range(0f, 1f)] private float cloudVerticalParallax = 0.02f;
        [SerializeField] private float cloudMinAltitudeOffset = 1.6f;
        [SerializeField] private float cloudMaxAltitudeOffset = 5.4f;
        [SerializeField] private float cloudDepthZ = 8f;
        [SerializeField] [Range(0.3f, 2f)] private float cloudMinScale = 0.75f;
        [SerializeField] [Range(0.4f, 2.5f)] private float cloudMaxScale = 1.35f;
        [SerializeField] private string cloudSortingLayerName = "Clouds";

        [Header("Repeating Scenery Parallax Layers")]
        [SerializeField] private ParallaxLayerSettings distantMountains = new ParallaxLayerSettings
        {
            layerName = "DistantMountains",
            horizontalParallax = 0.15f,
            verticalParallax = 0.05f,
            verticalOffset = -5.6f,
            depthZ = 6.0f,
            uniformScale = 1.25f,
            sortingLayerName = "FarBackground",
            sortingOrder = 0,
            tint = Color.white
        };

        [SerializeField] private ParallaxLayerSettings farHills = new ParallaxLayerSettings
        {
            layerName = "FarHills",
            horizontalParallax = 0.25f,
            verticalParallax = 0.10f,
            verticalOffset = -6.0f,
            depthZ = 4.5f,
            uniformScale = 1.15f,
            sortingLayerName = "FarBackground",
            sortingOrder = 10,
            tint = Color.white
        };

        [SerializeField] private ParallaxLayerSettings nearHills = new ParallaxLayerSettings
        {
            layerName = "NearHills",
            horizontalParallax = 0.40f,
            verticalParallax = 0.20f,
            verticalOffset = -6.2f,
            depthZ = 3.0f,
            uniformScale = 1.05f,
            sortingLayerName = "NearBackground",
            sortingOrder = 0,
            tint = Color.white
        };

        [Header("Background Vegetation (Decorative Hill Layer)")]
        [SerializeField] private Sprite[] backgroundTreeSprites;
        [SerializeField] private Sprite[] backgroundBushSprites;
        [SerializeField] [Range(0f, 1f)] private float vegetationHorizontalParallax = 0.60f;
        [SerializeField] [Range(0f, 1f)] private float vegetationVerticalParallax = 0.30f;
        [SerializeField] private float vegetationBaseY = -2.2f;
        [SerializeField] private float vegetationDepthZ = 2.0f;
        [SerializeField] [Min(2f)] private float vegetationSpacing = 5.5f;
        [SerializeField] [Range(0.3f, 1.5f)] private float treeMinScale = 0.50f;
        [SerializeField] [Range(0.4f, 1.8f)] private float treeMaxScale = 0.85f;
        [SerializeField] [Range(0.3f, 1.5f)] private float bushMinScale = 0.45f;
        [SerializeField] [Range(0.4f, 1.8f)] private float bushMaxScale = 0.80f;
        [SerializeField] private string vegetationSortingLayerName = "Environment";
        [SerializeField] [Range(0f, 8f)] private float vegetationSwayAmplitudeDegrees = 2.2f;
        [SerializeField] [Range(0.1f, 5f)] private float vegetationSwaySpeed = 1.35f;

        [Header("World-Space Terrain Decorations (Attached to Phase 4 Terrain)")]
        [SerializeField] private Sprite[] terrainDecorationSprites;
        [SerializeField] [Range(0f, 2f)] private float decorationDensityPer10Units = 1.4f;
        [SerializeField] [Range(5f, 45f)] private float maxDecorationSlopeDegrees = 28f;
        [SerializeField] private float decorationVerticalOffset = -0.04f;
        [SerializeField] private float decorationDepthZ = 0.05f;
        [SerializeField] [Range(0.25f, 1.5f)] private float decorationMinScale = 0.48f;
        [SerializeField] [Range(0.35f, 1.8f)] private float decorationMaxScale = 0.82f;
        [SerializeField] private string decorationSortingLayerName = "Terrain";
        [SerializeField] private int decorationSortingOrder = 5;
        [SerializeField] [Range(16, 160)] private int maxPooledDecorations = 96;

        public string EnvironmentId => environmentId;
        public string DisplayName => displayName;
        public int EnvironmentSeed => environmentSeed;

        public Sprite SkyGradientSprite => skyGradientSprite;
        public Color SkyTint => skyTint;
        public Color CameraFallbackSkyColor => cameraFallbackSkyColor;
        public float SkyDepthZ => skyDepthZ;
        public string SkySortingLayerName => skySortingLayerName;
        public int SkySortingOrder => skySortingOrder;

        public Sprite[] CloudSprites => cloudSprites;
        public int CloudCount => cloudCount;
        public float CloudDriftSpeed => cloudDriftSpeed;
        public float CloudHorizontalParallax => cloudHorizontalParallax;
        public float CloudVerticalParallax => cloudVerticalParallax;
        public float CloudMinAltitudeOffset => cloudMinAltitudeOffset;
        public float CloudMaxAltitudeOffset => cloudMaxAltitudeOffset;
        public float CloudDepthZ => cloudDepthZ;
        public float CloudMinScale => cloudMinScale;
        public float CloudMaxScale => cloudMaxScale;
        public string CloudSortingLayerName => cloudSortingLayerName;

        public ParallaxLayerSettings DistantMountains => distantMountains;
        public ParallaxLayerSettings FarHills => farHills;
        public ParallaxLayerSettings NearHills => nearHills;

        public Sprite[] BackgroundTreeSprites => backgroundTreeSprites;
        public Sprite[] BackgroundBushSprites => backgroundBushSprites;
        public float VegetationHorizontalParallax => vegetationHorizontalParallax;
        public float VegetationVerticalParallax => vegetationVerticalParallax;
        public float VegetationBaseY => vegetationBaseY;
        public float VegetationDepthZ => vegetationDepthZ;
        public float VegetationSpacing => vegetationSpacing;
        public float TreeMinScale => treeMinScale;
        public float TreeMaxScale => treeMaxScale;
        public float BushMinScale => bushMinScale;
        public float BushMaxScale => bushMaxScale;
        public string VegetationSortingLayerName => vegetationSortingLayerName;
        public float VegetationSwayAmplitudeDegrees => vegetationSwayAmplitudeDegrees;
        public float VegetationSwaySpeed => vegetationSwaySpeed;

        public Sprite[] TerrainDecorationSprites => terrainDecorationSprites;
        public float DecorationDensityPer10Units => decorationDensityPer10Units;
        public float MaxDecorationSlopeDegrees => maxDecorationSlopeDegrees;
        public float DecorationVerticalOffset => decorationVerticalOffset;
        public float DecorationDepthZ => decorationDepthZ;
        public float DecorationMinScale => decorationMinScale;
        public float DecorationMaxScale => decorationMaxScale;
        public string DecorationSortingLayerName => decorationSortingLayerName;
        public int DecorationSortingOrder => decorationSortingOrder;
        public int MaxPooledDecorations => maxPooledDecorations;

        public bool Validate(out string errorMessage)
        {
            if (string.IsNullOrWhiteSpace(environmentId))
            {
                errorMessage = "EnvironmentId must not be empty.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                errorMessage = "DisplayName must not be empty.";
                return false;
            }

            if (cloudCount < 0 || cloudDriftSpeed < 0f || cloudMaxAltitudeOffset < cloudMinAltitudeOffset)
            {
                errorMessage = "Cloud settings are invalid.";
                return false;
            }

            if (cloudMinScale <= 0f || cloudMaxScale < cloudMinScale)
            {
                errorMessage = "Cloud scale bounds must satisfy 0 < MinScale <= MaxScale.";
                return false;
            }

            if (!ValidateLayer(distantMountains, "DistantMountains", out errorMessage) ||
                !ValidateLayer(farHills, "FarHills", out errorMessage) ||
                !ValidateLayer(nearHills, "NearHills", out errorMessage))
            {
                return false;
            }

            if (distantMountains.horizontalParallax > farHills.horizontalParallax ||
                farHills.horizontalParallax > nearHills.horizontalParallax ||
                nearHills.horizontalParallax > vegetationHorizontalParallax)
            {
                errorMessage = "Parallax horizontal factors must increase monotonically from distant layers toward foreground.";
                return false;
            }

            if (vegetationSpacing <= 0.5f || treeMinScale <= 0f || treeMaxScale < treeMinScale || bushMinScale <= 0f || bushMaxScale < bushMinScale)
            {
                errorMessage = "Background vegetation spacing or scale values are invalid.";
                return false;
            }

            if (decorationDensityPer10Units < 0f || maxDecorationSlopeDegrees <= 0f || maxPooledDecorations < 8)
            {
                errorMessage = "Terrain decoration settings are invalid.";
                return false;
            }

            errorMessage = string.Empty;
            return true;
        }

        private static bool ValidateLayer(ParallaxLayerSettings layer, string label, out string error)
        {
            if (layer.horizontalParallax < 0f || layer.horizontalParallax > 1f ||
                layer.verticalParallax < 0f || layer.verticalParallax > 1f)
            {
                error = $"{label} parallax factors must lie within [0, 1].";
                return false;
            }

            if (layer.uniformScale <= 0.05f)
            {
                error = $"{label} uniformScale must be > 0.05.";
                return false;
            }

            error = string.Empty;
            return true;
        }

        public static EnvironmentConfig CreateRuntimeInstance(
            string id = "countryside_test",
            string name = "Test Countryside",
            int seed = 50501,
            float mountainsParallax = 0.15f,
            float farHillsParallax = 0.25f,
            float nearHillsParallax = 0.40f,
            float vegParallax = 0.60f)
        {
            EnvironmentConfig cfg = CreateInstance<EnvironmentConfig>();
            cfg.environmentId = id;
            cfg.displayName = name;
            cfg.environmentSeed = seed;
            cfg.distantMountains.horizontalParallax = mountainsParallax;
            cfg.farHills.horizontalParallax = farHillsParallax;
            cfg.nearHills.horizontalParallax = nearHillsParallax;
            cfg.vegetationHorizontalParallax = vegParallax;
            return cfg;
        }

        private void OnValidate()
        {
            cloudCount = Mathf.Clamp(cloudCount, 0, 16);
            cloudDriftSpeed = Mathf.Max(0f, cloudDriftSpeed);
            cloudMaxAltitudeOffset = Mathf.Max(cloudMinAltitudeOffset, cloudMaxAltitudeOffset);
            cloudMinScale = Mathf.Max(0.2f, cloudMinScale);
            cloudMaxScale = Mathf.Max(cloudMinScale, cloudMaxScale);
            vegetationSpacing = Mathf.Max(2f, vegetationSpacing);
            treeMinScale = Mathf.Max(0.2f, treeMinScale);
            treeMaxScale = Mathf.Max(treeMinScale, treeMaxScale);
            bushMinScale = Mathf.Max(0.2f, bushMinScale);
            bushMaxScale = Mathf.Max(bushMinScale, bushMaxScale);
            decorationMinScale = Mathf.Max(0.2f, decorationMinScale);
            decorationMaxScale = Mathf.Max(decorationMinScale, decorationMaxScale);
            maxPooledDecorations = Mathf.Clamp(maxPooledDecorations, 16, 160);
        }
    }
}
