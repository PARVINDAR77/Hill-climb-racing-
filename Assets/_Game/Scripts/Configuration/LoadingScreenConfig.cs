using System;
using UnityEngine;

namespace HillRacing.Configuration
{
    [Serializable]
    public struct GameplayTipEntry
    {
        [Tooltip("Future localization table key (unused until localization phase).")]
        public string localizationKey;

        [TextArea(1, 3)]
        public string defaultText;

        [Tooltip("True when this tip describes a gameplay feature planned for a later phase.")]
        public bool refersToPlannedFeature;
    }

    [CreateAssetMenu(fileName = "LoadingScreenConfig", menuName = "Hill Racing/Configuration/Loading Screen Config")]
    public sealed class LoadingScreenConfig : ScriptableObject
    {
        [Header("Branding Artwork")]
        [SerializeField] private Sprite studioLogo;
        [SerializeField] private Sprite gameLogo;
        [SerializeField] private Color splashBackgroundColor = new Color(0.0706f, 0.0941f, 0.1490f, 1f);

        [Header("Scene Transition")]
        [SerializeField] private string targetSceneName = "MainMenu";
        [SerializeField] [Min(0f)] private float transitionDuration = 0.35f;

        [Header("Studio Splash Timings (Seconds)")]
        [SerializeField] [Min(0f)] private float splashFadeInDuration = 0.4f;
        [SerializeField] [Min(0f)] private float splashVisibleDuration = 0.8f;
        [SerializeField] [Min(0f)] private float splashFadeOutDuration = 0.4f;
        [SerializeField] [Range(0.5f, 1.5f)] private float splashStartScale = 0.92f;
        [SerializeField] [Range(0.5f, 1.5f)] private float splashEndScale = 1.02f;

        [Header("Loading Progress & Pacing")]
        [SerializeField] [Min(0f)] private float minimumLoadingDuration = 0.6f;
        [SerializeField] [Range(0.5f, 20f)] private float progressSmoothingSpeed = 3.5f;
        [SerializeField] [Range(0f, 1f)] private float appInitWeight = 0.15f;
        [SerializeField] [Range(0f, 1f)] private float servicesWeight = 0.15f;
        [SerializeField] [Range(0f, 1f)] private float sceneLoadWeight = 0.65f;
        [SerializeField] [Range(0f, 1f)] private float finalizationWeight = 0.05f;

        [Header("Status Messages")]
        [SerializeField] private string initializingMessage = "Initializing game";
        [SerializeField] private string preparingResourcesMessage = "Preparing game resources";
        [SerializeField] private string loadingMenuMessage = "Loading main menu";
        [SerializeField] private string almostReadyMessage = "Almost ready";
        [SerializeField] private string readyMessage = "Ready!";

        [Header("Background & Vehicle Animation")]
        [SerializeField] [Min(0f)] private float cloudMovementSpeed = 28f;
        [SerializeField] [Min(0f)] private float parallaxSpeed = 14f;
        [SerializeField] [Min(0f)] private float groundScrollSpeed = 180f;
        [SerializeField] [Min(0f)] private float vehicleAnimationSpeed = 2.6f;
        [SerializeField] [Min(0f)] private float vehicleBounceAmplitude = 6.5f;
        [SerializeField] [Min(1f)] private float wheelVisualRadiusPixels = 62f;

        [Header("Gameplay Tips")]
        [SerializeField] [Min(0.5f)] private float tipDisplayDuration = 3.5f;
        [SerializeField] [Min(0.05f)] private float tipFadeDuration = 0.25f;
        [SerializeField] private GameplayTipEntry[] gameplayTips = DefaultTips();

        [Header("Error Presentation")]
        [SerializeField] private string genericErrorMessage = "Unable to start the game. Please try again.";
        [SerializeField] private string missingConfigErrorMessage = "Startup configuration could not be loaded.";
        [SerializeField] private string missingSceneErrorMessage = "Required game scene is unavailable.";
        [SerializeField] private string retryButtonLabel = "Retry";

        [Header("Optional Startup Audio")]
        [SerializeField] private AudioClip studioLogoAudioClip;
        [SerializeField] private AudioClip loadingIntroAudioClip;
        [SerializeField] private AudioClip loadingMusicClip;
        [SerializeField] [Range(0f, 1f)] private float startupAudioVolume = 0.75f;
        [SerializeField] [Min(0f)] private float audioFadeOutDuration = 0.3f;

        public Sprite StudioLogo => studioLogo;
        public Sprite GameLogo => gameLogo;
        public Color SplashBackgroundColor => splashBackgroundColor;
        public string TargetSceneName => targetSceneName;
        public float TransitionDuration => transitionDuration;
        public float SplashFadeInDuration => splashFadeInDuration;
        public float SplashVisibleDuration => splashVisibleDuration;
        public float SplashFadeOutDuration => splashFadeOutDuration;
        public float SplashStartScale => splashStartScale;
        public float SplashEndScale => splashEndScale;
        public float MinimumLoadingDuration => minimumLoadingDuration;
        public float ProgressSmoothingSpeed => progressSmoothingSpeed;
        public float AppInitWeight => appInitWeight;
        public float ServicesWeight => servicesWeight;
        public float SceneLoadWeight => sceneLoadWeight;
        public float FinalizationWeight => finalizationWeight;
        public string InitializingMessage => initializingMessage;
        public string PreparingResourcesMessage => preparingResourcesMessage;
        public string LoadingMenuMessage => loadingMenuMessage;
        public string AlmostReadyMessage => almostReadyMessage;
        public string ReadyMessage => readyMessage;
        public float CloudMovementSpeed => cloudMovementSpeed;
        public float ParallaxSpeed => parallaxSpeed;
        public float GroundScrollSpeed => groundScrollSpeed;
        public float VehicleAnimationSpeed => vehicleAnimationSpeed;
        public float VehicleBounceAmplitude => vehicleBounceAmplitude;
        public float WheelVisualRadiusPixels => wheelVisualRadiusPixels;
        public float TipDisplayDuration => tipDisplayDuration;
        public float TipFadeDuration => tipFadeDuration;
        public GameplayTipEntry[] GameplayTips => gameplayTips;
        public string GenericErrorMessage => genericErrorMessage;
        public string MissingConfigErrorMessage => missingConfigErrorMessage;
        public string MissingSceneErrorMessage => missingSceneErrorMessage;
        public string RetryButtonLabel => retryButtonLabel;
        public AudioClip StudioLogoAudioClip => studioLogoAudioClip;
        public AudioClip LoadingIntroAudioClip => loadingIntroAudioClip;
        public AudioClip LoadingMusicClip => loadingMusicClip;
        public float StartupAudioVolume => startupAudioVolume;
        public float AudioFadeOutDuration => audioFadeOutDuration;

        public bool Validate(out string errorMessage, string bootstrapSceneName = "Bootstrap")
        {
            if (string.IsNullOrWhiteSpace(targetSceneName))
            {
                errorMessage = "TargetSceneName must not be empty.";
                return false;
            }

            if (!string.IsNullOrWhiteSpace(bootstrapSceneName) &&
                string.Equals(targetSceneName.Trim(), bootstrapSceneName.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                errorMessage = "TargetSceneName cannot match Bootstrap scene name.";
                return false;
            }

            if (splashFadeInDuration < 0f || splashVisibleDuration < 0f || splashFadeOutDuration < 0f)
            {
                errorMessage = "Splash screen durations must be non-negative.";
                return false;
            }

            if (transitionDuration < 0f || minimumLoadingDuration < 0f)
            {
                errorMessage = "TransitionDuration and MinimumLoadingDuration must be non-negative.";
                return false;
            }

            if (progressSmoothingSpeed <= 0f)
            {
                errorMessage = "ProgressSmoothingSpeed must be greater than zero.";
                return false;
            }

            float weightSum = appInitWeight + servicesWeight + sceneLoadWeight + finalizationWeight;
            if (appInitWeight < 0f || servicesWeight < 0f || sceneLoadWeight <= 0f || finalizationWeight < 0f ||
                Mathf.Abs(weightSum - 1f) > 0.01f)
            {
                errorMessage = $"Loading stage weights must be non-negative (sceneLoadWeight > 0) and sum to 1.0 (actual: {weightSum:F3}).";
                return false;
            }

            if (tipDisplayDuration <= 0f)
            {
                errorMessage = "TipDisplayDuration must be greater than zero.";
                return false;
            }

            if (wheelVisualRadiusPixels <= 0f)
            {
                errorMessage = "WheelVisualRadiusPixels must be greater than zero.";
                return false;
            }

            errorMessage = string.Empty;
            return true;
        }

        public static LoadingScreenConfig CreateRuntimeInstance(
            string targetSceneName = "MainMenu",
            float splashFadeIn = 0.4f,
            float splashVisible = 0.8f,
            float splashFadeOut = 0.4f,
            float minimumLoadingDuration = 0.6f,
            float progressSmoothingSpeed = 3.5f,
            float transitionDuration = 0.35f)
        {
            LoadingScreenConfig instance = CreateInstance<LoadingScreenConfig>();
            instance.targetSceneName = targetSceneName;
            instance.splashFadeInDuration = splashFadeIn;
            instance.splashVisibleDuration = splashVisible;
            instance.splashFadeOutDuration = splashFadeOut;
            instance.minimumLoadingDuration = minimumLoadingDuration;
            instance.progressSmoothingSpeed = progressSmoothingSpeed;
            instance.transitionDuration = transitionDuration;
            instance.gameplayTips = DefaultTips();
            return instance;
        }

        public static GameplayTipEntry[] DefaultTips()
        {
            return new[]
            {
                new GameplayTipEntry { localizationKey = "tip_gas_hills", defaultText = "Use the gas pedal to climb steep hills.", refersToPlannedFeature = true },
                new GameplayTipEntry { localizationKey = "tip_air_balance", defaultText = "Balance your vehicle while jumping.", refersToPlannedFeature = true },
                new GameplayTipEntry { localizationKey = "tip_collect_fuel", defaultText = "Collect fuel to continue your adventure.", refersToPlannedFeature = true },
                new GameplayTipEntry { localizationKey = "tip_collect_coins", defaultText = "Collect coins to upgrade your vehicle.", refersToPlannedFeature = true },
                new GameplayTipEntry { localizationKey = "tip_upgrade_tires", defaultText = "Upgrade your tires for better grip.", refersToPlannedFeature = true },
                new GameplayTipEntry { localizationKey = "tip_upgrade_suspension", defaultText = "Improve suspension for smoother landings.", refersToPlannedFeature = true },
                new GameplayTipEntry { localizationKey = "tip_downhill_control", defaultText = "Control your speed on steep downhill roads.", refersToPlannedFeature = true },
                new GameplayTipEntry { localizationKey = "tip_protect_driver", defaultText = "Avoid landing directly on the driver's head.", refersToPlannedFeature = true }
            };
        }

        private void OnValidate()
        {
            splashFadeInDuration = Mathf.Max(0f, splashFadeInDuration);
            splashVisibleDuration = Mathf.Max(0f, splashVisibleDuration);
            splashFadeOutDuration = Mathf.Max(0f, splashFadeOutDuration);
            transitionDuration = Mathf.Max(0f, transitionDuration);
            minimumLoadingDuration = Mathf.Max(0f, minimumLoadingDuration);
            progressSmoothingSpeed = Mathf.Max(0.5f, progressSmoothingSpeed);
            tipDisplayDuration = Mathf.Max(0.5f, tipDisplayDuration);
            tipFadeDuration = Mathf.Clamp(tipFadeDuration, 0.05f, tipDisplayDuration * 0.45f);
            wheelVisualRadiusPixels = Mathf.Max(1f, wheelVisualRadiusPixels);
        }
    }
}
