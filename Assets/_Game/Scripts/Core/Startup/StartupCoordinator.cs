using System;
using System.Collections;
using HillRacing.Configuration;
using HillRacing.UI.Loading;
using UnityEngine;

namespace HillRacing.Core.Startup
{
    [DisallowMultipleComponent]
    public sealed class StartupCoordinator : MonoBehaviour
    {
        private static StartupCoordinator activeInstance;

        [Header("Configuration")]
        [SerializeField] private LoadingScreenConfig loadingConfig;

        [Header("Startup UI References")]
        [SerializeField] private SplashScreenController splashScreenController;
        [SerializeField] private LoadingScreenController loadingScreenController;
        [SerializeField] private ScreenTransitionController transitionController;

        [Header("Optional Audio")]
        [SerializeField] private AudioSource startupAudioSource;

        private SceneLoadingService sceneLoadingService;
        private Coroutine activeStartupCoroutine;

        public bool IsRunning { get; private set; }
        public bool HasCompleted { get; private set; }
        public bool HasFailed { get; private set; }
        public string LastFailureReason { get; private set; }
        public static StartupCoordinator ActiveInstance => activeInstance;

        public void ConfigureForTests(
            LoadingScreenConfig config,
            SplashScreenController splash,
            LoadingScreenController loading,
            ScreenTransitionController transition,
            SceneLoadingService customSceneLoadingService = null)
        {
            loadingConfig = config;
            splashScreenController = splash;
            loadingScreenController = loading;
            transitionController = transition;
            sceneLoadingService = customSceneLoadingService;
        }

        private void Awake()
        {
            if (activeInstance != null && activeInstance != this)
            {
                GameLogger.Warning("Duplicate StartupCoordinator detected. Destroying duplicate component.");
                Destroy(this);
                return;
            }

            activeInstance = this;
        }

        private void OnDestroy()
        {
            if (activeInstance == this)
            {
                activeInstance = null;
            }

            sceneLoadingService?.Reset();
        }

        public bool BeginStartup()
        {
            if (IsRunning || HasCompleted)
            {
                GameLogger.Warning("StartupCoordinator.BeginStartup ignored because startup is already running or completed.");
                return false;
            }

            HasFailed = false;
            LastFailureReason = string.Empty;
            IsRunning = true;
            activeStartupCoroutine = StartCoroutine(RunStartupSequenceRoutine(skipSplash: false));
            return true;
        }

        public void RetryStartup()
        {
            if (IsRunning)
            {
                GameLogger.Warning("RetryStartup ignored because a startup sequence is already active.");
                return;
            }

            if (HasCompleted)
            {
                return;
            }

            GameLogger.Info("Retrying startup sequence after recoverable error.");
            sceneLoadingService?.Reset();
            HasFailed = false;
            LastFailureReason = string.Empty;
            loadingScreenController?.HideError();
            IsRunning = true;
            activeStartupCoroutine = StartCoroutine(RunStartupSequenceRoutine(skipSplash: true));
        }

        private IEnumerator RunStartupSequenceRoutine(bool skipSplash)
        {
            // Initial visual state
            if (transitionController != null)
            {
                transitionController.SetImmediate(0f, blockInput: false);
            }

            splashScreenController?.HideImmediate();
            loadingScreenController?.HideImmediate();

            // Stage 1: Validate core application initialization and LoadingScreenConfig
            if (!ValidateStartupPrerequisites(out string playerMessage, out string diagnosticMessage))
            {
                FailStartup(playerMessage, diagnosticMessage, allowRetry: true);
                yield break;
            }

            // Stage 2: Studio Splash Screen
            if (!skipSplash && splashScreenController != null)
            {
                AppServices.GameState?.SetState(GameState.Splash);
                yield return splashScreenController.PlaySplashRoutine(loadingConfig, startupAudioSource);

                if (transitionController != null && loadingConfig.TransitionDuration > 0.001f)
                {
                    yield return transitionController.FadeToBlack(loadingConfig.TransitionDuration * 0.5f);
                }
            }

            // Stage 3: Prepare & Display Loading Screen
            AppServices.GameState?.SetState(GameState.Loading);

            if (loadingScreenController != null)
            {
                loadingScreenController.Initialize(loadingConfig, RetryStartup);
                loadingScreenController.Show();
                loadingScreenController.SetStatusMessage(loadingConfig.InitializingMessage, animateDots: true);
                loadingScreenController.ReportProgress(1f, 0f, 0f, 0f, allWorkComplete: false);
                loadingScreenController.TickProgress(Time.unscaledDeltaTime);
            }

            StartOptionalLoadingAudio();

            if (transitionController != null && transitionController.CurrentAlpha > 0.01f)
            {
                yield return transitionController.FadeFromBlack(loadingConfig.TransitionDuration * 0.5f);
            }

            float loadingStartTime = Time.unscaledTime;

            // Stage 4: Required configuration and services readiness
            loadingScreenController?.SetStatusMessage(loadingConfig.PreparingResourcesMessage, animateDots: true);

            if (sceneLoadingService == null)
            {
                ISceneLoader sceneLoader = AppServices.SceneLoader;
                if (sceneLoader == null)
                {
                    FailStartup(
                        loadingConfig.GenericErrorMessage,
                        "AppServices.SceneLoader is null during startup.",
                        allowRetry: true);
                    yield break;
                }

                sceneLoadingService = new SceneLoadingService(sceneLoader);
            }

            string targetScene = ResolveTargetSceneName();
            if (!sceneLoadingService.ValidateTargetScene(targetScene, out string sceneValidationError))
            {
                FailStartup(
                    loadingConfig.MissingSceneErrorMessage,
                    sceneValidationError,
                    allowRetry: true);
                yield break;
            }

            loadingScreenController?.ReportProgress(1f, 1f, 0f, 0f, allWorkComplete: false);
            yield return null;

            // Stage 5: Real asynchronous scene loading
            loadingScreenController?.SetStatusMessage(loadingConfig.LoadingMenuMessage, animateDots: true);

            if (!sceneLoadingService.BeginLoadAsync(targetScene, holdActivation: true))
            {
                FailStartup(
                    loadingConfig.MissingSceneErrorMessage,
                    sceneLoadingService.LastError,
                    allowRetry: true);
                yield break;
            }

            bool almostReadyMessageShown = false;

            while (!sceneLoadingService.IsReadyToActivate)
            {
                if (sceneLoadingService.HasError)
                {
                    FailStartup(
                        loadingConfig.GenericErrorMessage,
                        sceneLoadingService.LastError,
                        allowRetry: true);
                    yield break;
                }

                float normalizedSceneProgress = sceneLoadingService.NormalizedProgress;
                if (!almostReadyMessageShown && normalizedSceneProgress >= 0.85f)
                {
                    almostReadyMessageShown = true;
                    loadingScreenController?.SetStatusMessage(loadingConfig.AlmostReadyMessage, animateDots: true);
                }

                loadingScreenController?.ReportProgress(1f, 1f, normalizedSceneProgress, 0f, allWorkComplete: false);
                loadingScreenController?.TickProgress(Time.unscaledDeltaTime);
                yield return null;
            }

            // Stage 6: Final readiness (wait short configurable minimum visibility & smooth bar to 100%)
            loadingScreenController?.SetStatusMessage(loadingConfig.AlmostReadyMessage, animateDots: true);
            loadingScreenController?.ReportProgress(1f, 1f, 1f, 0.5f, allWorkComplete: false);

            while ((Time.unscaledTime - loadingStartTime) < loadingConfig.MinimumLoadingDuration)
            {
                loadingScreenController?.TickProgress(Time.unscaledDeltaTime);
                yield return null;
            }

            loadingScreenController?.SetStatusMessage(loadingConfig.ReadyMessage, animateDots: false);
            loadingScreenController?.ReportProgress(1f, 1f, 1f, 1f, allWorkComplete: true);

            // Allow displayed progress bar to smoothly reach 100% (with bounded safety cap)
            float completionWait = 0f;
            const float maxCompletionWait = 2.0f;
            while (loadingScreenController != null &&
                   loadingScreenController.ProgressPresenter != null &&
                   !loadingScreenController.ProgressPresenter.IsVisuallyComplete &&
                   completionWait < maxCompletionWait)
            {
                float dt = Time.unscaledDeltaTime;
                completionWait += dt;
                loadingScreenController.TickProgress(dt);
                yield return null;
            }

            loadingScreenController?.TickProgress(1f);

            // Stage 7: Fade out & activate target scene
            if (startupAudioSource != null && startupAudioSource.isPlaying && loadingConfig.AudioFadeOutDuration > 0.001f)
            {
                StartCoroutine(FadeOutAudioRoutine(loadingConfig.AudioFadeOutDuration));
            }

            if (transitionController != null)
            {
                yield return transitionController.FadeToBlack(loadingConfig.TransitionDuration);
            }

            if (!sceneLoadingService.ActivateLoadedScene())
            {
                FailStartup(
                    loadingConfig.GenericErrorMessage,
                    sceneLoadingService.LastError,
                    allowRetry: true);
                yield break;
            }

            while (!sceneLoadingService.IsCompleted)
            {
                yield return null;
            }

            if (string.Equals(targetScene, "MainMenu", StringComparison.OrdinalIgnoreCase))
            {
                AppServices.GameState?.SetState(GameState.MainMenu);
            }

            HasCompleted = true;
            IsRunning = false;
            activeStartupCoroutine = null;

            // Release references to Bootstrap-scoped UI objects after MainMenu activates.
            splashScreenController = null;
            loadingScreenController = null;
            transitionController = null;
            sceneLoadingService.Reset();

            GameLogger.Info($"Startup sequence completed. Active scene: '{targetScene}'.");
        }

        private bool ValidateStartupPrerequisites(out string playerMessage, out string diagnosticMessage)
        {
            if (loadingConfig == null)
            {
                playerMessage = "Startup configuration could not be loaded.";
                diagnosticMessage = "StartupCoordinator is missing LoadingScreenConfig reference.";
                return false;
            }

            string bootstrapName = AppServices.Config != null ? AppServices.Config.BootstrapSceneName : "Bootstrap";
            if (!loadingConfig.Validate(out string configError, bootstrapName))
            {
                playerMessage = loadingConfig.MissingConfigErrorMessage;
                diagnosticMessage = $"LoadingScreenConfig validation failed: {configError}";
                return false;
            }

            if (!AppServices.IsInitialized)
            {
                AppBootstrapper bootstrapper = AppBootstrapper.ActiveInstance;
                if (bootstrapper == null || !bootstrapper.InitializeApplication())
                {
                    playerMessage = loadingConfig.GenericErrorMessage;
                    diagnosticMessage = "Core application services failed to initialize prior to StartupCoordinator.";
                    return false;
                }
            }

            if (loadingScreenController == null)
            {
                playerMessage = loadingConfig.GenericErrorMessage;
                diagnosticMessage = "StartupCoordinator is missing LoadingScreenController reference.";
                return false;
            }

            playerMessage = string.Empty;
            diagnosticMessage = string.Empty;
            return true;
        }

        private string ResolveTargetSceneName()
        {
            if (loadingConfig != null && !string.IsNullOrWhiteSpace(loadingConfig.TargetSceneName))
            {
                return loadingConfig.TargetSceneName.Trim();
            }

            if (AppServices.Config != null && !string.IsNullOrWhiteSpace(AppServices.Config.DefaultSceneName))
            {
                return AppServices.Config.DefaultSceneName.Trim();
            }

            return "MainMenu";
        }

        private void FailStartup(string playerFacingMessage, string diagnosticMessage, bool allowRetry)
        {
            HasFailed = true;
            LastFailureReason = diagnosticMessage;
            IsRunning = false;
            activeStartupCoroutine = null;

            GameLogger.Error($"Startup failed: {diagnosticMessage}");

            splashScreenController?.HideImmediate();
            if (transitionController != null)
            {
                transitionController.SetImmediate(0f, blockInput: false);
            }

            if (loadingScreenController != null)
            {
                loadingScreenController.Initialize(loadingConfig, RetryStartup);
                loadingScreenController.ShowError(playerFacingMessage, allowRetry);
            }
        }

        private void StartOptionalLoadingAudio()
        {
            if (startupAudioSource == null || loadingConfig == null)
            {
                return;
            }

            if (loadingConfig.LoadingIntroAudioClip != null)
            {
                startupAudioSource.PlayOneShot(loadingConfig.LoadingIntroAudioClip, loadingConfig.StartupAudioVolume);
            }

            if (loadingConfig.LoadingMusicClip != null)
            {
                startupAudioSource.clip = loadingConfig.LoadingMusicClip;
                startupAudioSource.volume = loadingConfig.StartupAudioVolume;
                startupAudioSource.loop = true;
                startupAudioSource.Play();
            }
        }

        private IEnumerator FadeOutAudioRoutine(float duration)
        {
            if (startupAudioSource == null)
            {
                yield break;
            }

            float startVolume = startupAudioSource.volume;
            float elapsed = 0f;
            while (elapsed < duration && startupAudioSource != null)
            {
                elapsed += Time.unscaledDeltaTime;
                startupAudioSource.volume = Mathf.Lerp(startVolume, 0f, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            if (startupAudioSource != null)
            {
                startupAudioSource.Stop();
                startupAudioSource.volume = startVolume;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            activeInstance = null;
        }
    }
}
