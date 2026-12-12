using UnityEngine;

namespace HillRacing.Configuration
{
    [CreateAssetMenu(fileName = "GameConfig", menuName = "Hill Racing/Configuration/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        public const int MinSupportedFrameRate = 30;
        public const int MaxSupportedFrameRate = 120;

        [Header("Performance & Display")]
        [SerializeField]
        [Range(MinSupportedFrameRate, MaxSupportedFrameRate)]
        private int targetFrameRate = 60;

        [SerializeField]
        private Vector2Int referenceResolution = new Vector2Int(1920, 1080);

        [SerializeField]
        private bool enableVSync;

        [SerializeField]
        private bool preventScreenSleep = true;

        [Header("Scene Flow")]
        [SerializeField]
        private string bootstrapSceneName = "Bootstrap";

        [SerializeField]
        private string defaultSceneName = "MainMenu";

        [SerializeField]
        private string gameplaySceneName = "Gameplay";

        [SerializeField]
        private bool autoTransitionFromBootstrap = true;

        [Header("Diagnostics")]
        [SerializeField]
        private bool enableDevelopmentLogging = true;

        public int TargetFrameRate => targetFrameRate;
        public Vector2Int ReferenceResolution => referenceResolution;
        public bool EnableVSync => enableVSync;
        public bool PreventScreenSleep => preventScreenSleep;
        public string BootstrapSceneName => bootstrapSceneName;
        public string DefaultSceneName => defaultSceneName;
        public string GameplaySceneName => gameplaySceneName;
        public bool AutoTransitionFromBootstrap => autoTransitionFromBootstrap;
        public bool EnableDevelopmentLogging => enableDevelopmentLogging;

        public bool Validate(out string errorMessage)
        {
            if (targetFrameRate < MinSupportedFrameRate || targetFrameRate > MaxSupportedFrameRate)
            {
                errorMessage = $"TargetFrameRate ({targetFrameRate}) must be between {MinSupportedFrameRate} and {MaxSupportedFrameRate}.";
                return false;
            }

            if (referenceResolution.x <= 0 || referenceResolution.y <= 0)
            {
                errorMessage = $"ReferenceResolution ({referenceResolution.x}x{referenceResolution.y}) must have positive width and height.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(bootstrapSceneName))
            {
                errorMessage = "BootstrapSceneName must not be empty.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(defaultSceneName))
            {
                errorMessage = "DefaultSceneName must not be empty.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(gameplaySceneName))
            {
                errorMessage = "GameplaySceneName must not be empty.";
                return false;
            }

            if (string.Equals(defaultSceneName.Trim(), bootstrapSceneName.Trim(), System.StringComparison.OrdinalIgnoreCase))
            {
                errorMessage = "DefaultSceneName cannot match BootstrapSceneName because it would create a bootstrap reload loop.";
                return false;
            }

            errorMessage = string.Empty;
            return true;
        }

        public static GameConfig CreateRuntimeInstance(
            int targetFrameRate = 60,
            Vector2Int? referenceResolution = null,
            string bootstrapSceneName = "Bootstrap",
            string defaultSceneName = "MainMenu",
            string gameplaySceneName = "Gameplay",
            bool enableDevelopmentLogging = true,
            bool enableVSync = false,
            bool preventScreenSleep = true,
            bool autoTransitionFromBootstrap = true)
        {
            GameConfig instance = CreateInstance<GameConfig>();
            instance.targetFrameRate = targetFrameRate;
            instance.referenceResolution = referenceResolution ?? new Vector2Int(1920, 1080);
            instance.bootstrapSceneName = bootstrapSceneName;
            instance.defaultSceneName = defaultSceneName;
            instance.gameplaySceneName = gameplaySceneName;
            instance.enableDevelopmentLogging = enableDevelopmentLogging;
            instance.enableVSync = enableVSync;
            instance.preventScreenSleep = preventScreenSleep;
            instance.autoTransitionFromBootstrap = autoTransitionFromBootstrap;
            return instance;
        }

        private void OnValidate()
        {
            targetFrameRate = Mathf.Clamp(targetFrameRate, MinSupportedFrameRate, MaxSupportedFrameRate);
            referenceResolution.x = Mathf.Max(1, referenceResolution.x);
            referenceResolution.y = Mathf.Max(1, referenceResolution.y);
        }
    }
}
