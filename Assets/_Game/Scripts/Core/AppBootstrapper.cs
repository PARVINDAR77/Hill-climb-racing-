using System;
using HillRacing.Configuration;
using HillRacing.Core.Startup;
using UnityEngine;

namespace HillRacing.Core
{
    [DisallowMultipleComponent]
    public sealed class AppBootstrapper : MonoBehaviour
    {
        private static AppBootstrapper activeInstance;

        [Header("Configuration")]
        [SerializeField]
        private GameConfig gameConfig;

        [SerializeField]
        private ContentCatalog contentCatalog;

        [Header("Startup Orchestration")]
        [SerializeField]
        private StartupCoordinator startupCoordinator;

        public bool IsBootstrapped { get; private set; }
        public static AppBootstrapper ActiveInstance => activeInstance;

        public void ConfigureForTests(GameConfig runtimeConfig, StartupCoordinator coordinator = null)
        {
            gameConfig = runtimeConfig;
            startupCoordinator = coordinator;
        }

        private void Awake()
        {
            if (activeInstance != null && activeInstance != this)
            {
                GameLogger.Warning("Duplicate AppBootstrapper detected. Destroying duplicate instance.");
                Destroy(gameObject);
                return;
            }

            activeInstance = this;
            DontDestroyOnLoad(gameObject);

            InitializeApplication();
        }

        private void Start()
        {
            if (startupCoordinator != null)
            {
                if (!IsBootstrapped)
                {
                    InitializeApplication();
                }

                startupCoordinator.BeginStartup();
                return;
            }

            if (!IsBootstrapped || gameConfig == null || !gameConfig.AutoTransitionFromBootstrap)
            {
                return;
            }

            ISceneLoader sceneLoader = AppServices.SceneLoader;
            if (sceneLoader == null)
            {
                GameLogger.Error("SceneLoader service is not available after bootstrap initialization.");
                return;
            }

            if (!string.Equals(sceneLoader.ActiveSceneName, gameConfig.BootstrapSceneName, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            TransitionToDefaultScene(sceneLoader);
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && AppServices.Save != null)
            {
                AppServices.Save.SaveNow();
            }
        }

        private void OnApplicationQuit()
        {
            if (AppServices.Save != null)
            {
                AppServices.Save.SaveNow();
            }
        }

        private void OnDestroy()
        {
            if (activeInstance == this)
            {
                activeInstance = null;
                AppServices.Reset();
            }
        }

        public bool InitializeApplication()
        {
            if (IsBootstrapped)
            {
                return true;
            }

            if (gameConfig == null)
            {
                GameLogger.Error("AppBootstrapper is missing a GameConfig reference. Assign GameConfig.asset in the Inspector.");
                return false;
            }

            if (!gameConfig.Validate(out string validationError))
            {
                GameLogger.Error($"GameConfig validation failed: {validationError}");
                return false;
            }

            ApplyRuntimeSettings(gameConfig);

            GameLogger.Configure(gameConfig.EnableDevelopmentLogging);

            IGameStateService gameState = new GameStateManager(GameState.Bootstrapping);
            ISceneLoader sceneLoader = new SceneLoaderService();

            if (AppServices.IsInitialized)
            {
                AppServices.Reset();
            }

            AppServices.Initialize(gameConfig, gameState, sceneLoader);

            if (contentCatalog != null)
            {
                AppServices.EnsureProgressionServices(contentCatalog, transform);
            }

            IsBootstrapped = true;

            GameLogger.Info(
                $"Application initialized. TargetFPS={gameConfig.TargetFrameRate}, " +
                $"ReferenceResolution={gameConfig.ReferenceResolution.x}x{gameConfig.ReferenceResolution.y}, " +
                $"DefaultScene='{gameConfig.DefaultSceneName}'.");

            return true;
        }

        private static void ApplyRuntimeSettings(GameConfig config)
        {
            QualitySettings.vSyncCount = config.EnableVSync ? 1 : 0;
            Application.targetFrameRate = config.TargetFrameRate;
            Screen.sleepTimeout = config.PreventScreenSleep ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
        }

        private void TransitionToDefaultScene(ISceneLoader sceneLoader)
        {
            string targetScene = gameConfig.DefaultSceneName;

            if (!sceneLoader.CanLoadScene(targetScene))
            {
                GameLogger.Error($"Default scene '{targetScene}' is not registered or enabled in Build Settings.");
                return;
            }

            AppServices.GameState?.SetState(GameState.Loading);

            if (sceneLoader.LoadScene(targetScene) &&
                string.Equals(targetScene, "MainMenu", StringComparison.OrdinalIgnoreCase))
            {
                AppServices.GameState?.SetState(GameState.MainMenu);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            activeInstance = null;
        }
    }
}
