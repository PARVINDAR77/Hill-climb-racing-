using UnityEngine;

namespace HillRacing.Configuration
{
    public enum StageWeatherEffect
    {
        None = 0,
        DustMotes = 1,
        Snowfall = 2,
        LunarDust = 3,
        CaveSpores = 4
    }

    [CreateAssetMenu(fileName = "Stage_Config", menuName = "Hill Racing/Stages/Stage Config")]
    public sealed class StageConfig : ScriptableObject
    {
        [Header("Identification")]
        [SerializeField] private string stageId = "countryside";
        [SerializeField] private string displayName = "Countryside";
        [SerializeField] [TextArea(2, 4)] private string description = "Rolling green hills, farm meadows, and balanced grip.";
        [SerializeField] private string difficultyLabel = "Easy";
        [SerializeField] [Min(0)] private int unlockCost = 0;
        [SerializeField] private Sprite previewSprite;

        [Header("Stage Systems")]
        [SerializeField] private TerrainConfig terrainConfig;
        [SerializeField] private EnvironmentConfig environmentConfig;
        [SerializeField] private GameObject environmentPrefab;
        [SerializeField] private CameraConfig cameraConfig;
        [SerializeField] private CollectibleSpawnConfig collectibleConfig;
        [SerializeField] private PhysicsMaterial2D surfacePhysicsMaterial;

        [Header("Stage Physics & Atmosphere")]
        [SerializeField] [Range(-20f, -1.0f)] private float gravityY = -9.81f;
        [SerializeField] private string musicTrackId = "music_countryside";
        [SerializeField] private StageWeatherEffect weatherEffect = StageWeatherEffect.None;
        [SerializeField] private Color surfaceDustTint = new Color(0.70f, 0.50f, 0.30f, 0.75f);

        public string StageId => stageId;
        public string DisplayName => displayName;
        public string Description => description;
        public string DifficultyLabel => difficultyLabel;
        public int UnlockCost => unlockCost;
        public Sprite PreviewSprite => previewSprite;
        public TerrainConfig TerrainConfig => terrainConfig;
        public EnvironmentConfig EnvironmentConfig => environmentConfig;
        public GameObject EnvironmentPrefab => environmentPrefab;
        public CameraConfig CameraConfig => cameraConfig;
        public CollectibleSpawnConfig CollectibleConfig => collectibleConfig;
        public PhysicsMaterial2D SurfacePhysicsMaterial => surfacePhysicsMaterial;
        public float GravityY => gravityY;
        public string MusicTrackId => musicTrackId;
        public StageWeatherEffect WeatherEffect => weatherEffect;
        public Color SurfaceDustTint => surfaceDustTint;

        public bool Validate(out string errorMessage)
        {
            if (string.IsNullOrWhiteSpace(stageId))
            {
                errorMessage = "StageId must not be empty.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                errorMessage = "Stage DisplayName must not be empty.";
                return false;
            }

            if (unlockCost < 0)
            {
                errorMessage = "Stage UnlockCost must be non-negative.";
                return false;
            }

            if (gravityY >= -0.5f || gravityY < -25f)
            {
                errorMessage = $"Stage GravityY ({gravityY}) must be within [-25, -0.5].";
                return false;
            }

            if (terrainConfig != null && !terrainConfig.Validate(out string terrainErr))
            {
                errorMessage = $"Stage '{stageId}' TerrainConfig invalid: {terrainErr}";
                return false;
            }

            if (environmentConfig != null && !environmentConfig.Validate(out string envErr))
            {
                errorMessage = $"Stage '{stageId}' EnvironmentConfig invalid: {envErr}";
                return false;
            }

            errorMessage = string.Empty;
            return true;
        }

        public static StageConfig CreateRuntimeInstance(
            string id = "countryside",
            string name = "Countryside",
            int cost = 0,
            float gravity = -9.81f,
            TerrainConfig terrain = null,
            EnvironmentConfig env = null)
        {
            StageConfig cfg = CreateInstance<StageConfig>();
            cfg.stageId = id;
            cfg.displayName = name;
            cfg.unlockCost = cost;
            cfg.gravityY = gravity;
            cfg.terrainConfig = terrain;
            cfg.environmentConfig = env;
            return cfg;
        }
    }
}
