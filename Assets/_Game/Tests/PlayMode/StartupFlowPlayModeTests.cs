using System.Collections;
using HillRacing.Configuration;
using HillRacing.Core;
using HillRacing.Core.Startup;
using HillRacing.UI.Loading;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace HillRacing.Tests.PlayMode
{
    [TestFixture]
    public sealed class StartupFlowPlayModeTests
    {
        private sealed class SteppedAsyncOp : IAsyncSceneOperation
        {
            public float Progress { get; set; }
            public bool IsDone { get; set; }
            public bool AllowSceneActivation { get; set; } = true;
        }

        private GameObject testRoot;
        private GameConfig testGameConfig;
        private LoadingScreenConfig testLoadingConfig;

        [TearDown]
        public void TearDown()
        {
            if (testRoot != null)
            {
                Object.Destroy(testRoot);
                testRoot = null;
            }

            if (testGameConfig != null)
            {
                Object.Destroy(testGameConfig);
                testGameConfig = null;
            }

            if (testLoadingConfig != null)
            {
                Object.Destroy(testLoadingConfig);
                testLoadingConfig = null;
            }

            if (AppBootstrapper.ActiveInstance != null)
            {
                Object.Destroy(AppBootstrapper.ActiveInstance.gameObject);
            }

            AppServices.Reset();
        }

        [UnityTest]
        public IEnumerator StartupCoordinator_RunsSplashLoadingAndCompletesAsyncTransition()
        {
            testGameConfig = GameConfig.CreateRuntimeInstance(autoTransitionFromBootstrap: false);
            testLoadingConfig = LoadingScreenConfig.CreateRuntimeInstance(
                targetSceneName: "MainMenu",
                splashFadeIn: 0.05f,
                splashVisible: 0.05f,
                splashFadeOut: 0.05f,
                minimumLoadingDuration: 0.05f,
                progressSmoothingSpeed: 15f,
                transitionDuration: 0.05f);

            var fakeOp = new SteppedAsyncOp { Progress = 0.25f, IsDone = false };
            var customSceneService = new SceneLoadingService(
                canLoadSceneCheck: name => name == "MainMenu",
                asyncLoadFactory: _ => fakeOp);

            StartupHarness harness = CreateStartupHarness(testGameConfig, testLoadingConfig, customSceneService);

            Assert.IsTrue(harness.Coordinator.BeginStartup());
            // Duplicate begin must be ignored
            LogAssert.Expect(LogType.Warning, "[HillRacing] StartupCoordinator.BeginStartup ignored because startup is already running or completed.");
            Assert.IsFalse(harness.Coordinator.BeginStartup());

            // Wait for splash screen to run and finish
            float timeout = 3f;
            while (!harness.Splash.HasCompleted && timeout > 0f)
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.IsTrue(harness.Splash.HasCompleted, "Splash screen should complete.");

            // Wait until async scene load starts
            timeout = 2f;
            while (!customSceneService.IsLoading && timeout > 0f)
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.IsTrue(customSceneService.IsLoading, "Async scene load should be active.");
            Assert.IsFalse(fakeOp.AllowSceneActivation, "Activation should be held until ready.");

            // Advance progress gradually to 0.9
            fakeOp.Progress = 0.6f;
            yield return null;
            fakeOp.Progress = 0.9f;

            // Wait until StartupCoordinator grants AllowSceneActivation
            timeout = 3f;
            while (!fakeOp.AllowSceneActivation && timeout > 0f)
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.IsTrue(fakeOp.AllowSceneActivation, "Coordinator should activate scene once loading completes.");
            Assert.AreEqual(100, harness.ProgressPresenter.DisplayedPercentage);

            // Finish scene activation
            fakeOp.IsDone = true;
            yield return null;
            yield return null;

            Assert.IsTrue(harness.Coordinator.HasCompleted);
            Assert.IsFalse(harness.Coordinator.IsRunning);
            Assert.AreEqual(GameState.MainMenu, AppServices.GameState.CurrentState);
        }

        [UnityTest]
        public IEnumerator StartupCoordinator_ShowsErrorOnMissingSceneAndRecoversOnRetry()
        {
            testGameConfig = GameConfig.CreateRuntimeInstance(autoTransitionFromBootstrap: false);
            testLoadingConfig = LoadingScreenConfig.CreateRuntimeInstance(
                targetSceneName: "MainMenu",
                splashFadeIn: 0.02f,
                splashVisible: 0.02f,
                splashFadeOut: 0.02f,
                minimumLoadingDuration: 0.02f,
                progressSmoothingSpeed: 18f,
                transitionDuration: 0.02f);

            bool sceneAvailable = false;
            var fakeOp = new SteppedAsyncOp { Progress = 0.9f, IsDone = false };
            var customSceneService = new SceneLoadingService(
                canLoadSceneCheck: _ => sceneAvailable,
                asyncLoadFactory: _ => fakeOp);

            StartupHarness harness = CreateStartupHarness(testGameConfig, testLoadingConfig, customSceneService);

            LogAssert.Expect(LogType.Error, "[HillRacing] Startup failed: Scene 'MainMenu' is not registered or enabled in Build Settings.");
            harness.Coordinator.BeginStartup();

            float timeout = 3f;
            while (!harness.Coordinator.HasFailed && timeout > 0f)
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.IsTrue(harness.Coordinator.HasFailed, "Startup should fail when target scene is unavailable.");
            Assert.IsTrue(harness.Loading.IsErrorVisible, "Error panel should be displayed on startup failure.");
            Assert.IsFalse(harness.Coordinator.HasCompleted);

            // Make scene available and retry
            sceneAvailable = true;
            harness.Coordinator.RetryStartup();

            timeout = 3f;
            while (!fakeOp.AllowSceneActivation && timeout > 0f)
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.IsFalse(harness.Loading.IsErrorVisible);
            Assert.IsTrue(fakeOp.AllowSceneActivation);

            fakeOp.IsDone = true;
            yield return null;
            yield return null;

            Assert.IsTrue(harness.Coordinator.HasCompleted);
            Assert.IsFalse(harness.Coordinator.HasFailed);
            Assert.AreEqual(1, Object.FindObjectsByType<AppBootstrapper>().Length);
        }

        [UnityTest]
        public IEnumerator BootstrapScene_EndToEndLoadsMainMenuAsynchronously()
        {
            if (!Application.CanStreamedLevelBeLoaded("Bootstrap") || !Application.CanStreamedLevelBeLoaded("MainMenu"))
            {
                Assert.Ignore("Bootstrap and MainMenu must be enabled in Build Settings for end-to-end scene test.");
            }

            AsyncOperation loadBoot = SceneManager.LoadSceneAsync("Bootstrap", LoadSceneMode.Single);
            while (loadBoot != null && !loadBoot.isDone)
            {
                yield return null;
            }

            float timeout = 10f;
            while (SceneManager.GetActiveScene().name != "MainMenu" && timeout > 0f)
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name, "Bootstrap should transition asynchronously to MainMenu.");
            Assert.IsTrue(AppServices.IsInitialized);
            Assert.AreEqual(GameState.MainMenu, AppServices.GameState.CurrentState);
            Assert.AreEqual(1, Object.FindObjectsByType<AppBootstrapper>().Length);
        }

        private StartupHarness CreateStartupHarness(
            GameConfig gameCfg,
            LoadingScreenConfig loadCfg,
            SceneLoadingService customSceneService)
        {
            testRoot = new GameObject("StartupTestHarness");
            testRoot.SetActive(false);

            AppBootstrapper bootstrapper = testRoot.AddComponent<AppBootstrapper>();
            StartupCoordinator coordinator = testRoot.AddComponent<StartupCoordinator>();
            bootstrapper.ConfigureForTests(gameCfg, coordinator: null);

            GameObject splashObj = new GameObject("Splash");
            splashObj.transform.SetParent(testRoot.transform);
            CanvasGroup splashCg = splashObj.AddComponent<CanvasGroup>();
            Image splashBg = splashObj.AddComponent<Image>();
            GameObject logoObj = new GameObject("Logo");
            logoObj.transform.SetParent(splashObj.transform);
            Image logoImg = logoObj.AddComponent<Image>();
            SplashScreenController splashCtrl = splashObj.AddComponent<SplashScreenController>();
            splashCtrl.ConfigureForTests(splashCg, splashBg, logoImg, logoObj.GetComponent<RectTransform>());

            GameObject loadObj = new GameObject("Loading");
            loadObj.transform.SetParent(testRoot.transform);
            CanvasGroup loadCg = loadObj.AddComponent<CanvasGroup>();
            LoadingProgressPresenter presenter = loadObj.AddComponent<LoadingProgressPresenter>();
            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(loadObj.transform);
            Image fillImg = fillObj.AddComponent<Image>();
            GameObject pctObj = new GameObject("Pct");
            pctObj.transform.SetParent(loadObj.transform);
            TextMeshProUGUI pctTxt = pctObj.AddComponent<TextMeshProUGUI>();
            presenter.ConfigureForTests(fillImg, pctTxt);

            GameObject statusObj = new GameObject("Status");
            statusObj.transform.SetParent(loadObj.transform);
            TextMeshProUGUI statusTxt = statusObj.AddComponent<TextMeshProUGUI>();

            GameObject errObj = new GameObject("ErrorPanel");
            errObj.transform.SetParent(loadObj.transform);
            errObj.SetActive(false);
            TextMeshProUGUI errTxt = errObj.AddComponent<TextMeshProUGUI>();
            GameObject btnObj = new GameObject("RetryBtn");
            btnObj.transform.SetParent(errObj.transform);
            Button retryBtn = btnObj.AddComponent<Button>();

            LoadingScreenController loadCtrl = loadObj.AddComponent<LoadingScreenController>();
            loadCtrl.ConfigureForTests(loadCg, presenter, statusTxt, errObj, errTxt, retryBtn);

            GameObject transObj = new GameObject("Transition");
            transObj.transform.SetParent(testRoot.transform);
            CanvasGroup transCg = transObj.AddComponent<CanvasGroup>();
            ScreenTransitionController transCtrl = transObj.AddComponent<ScreenTransitionController>();
            transCtrl.ConfigureForTests(transCg);

            coordinator.ConfigureForTests(loadCfg, splashCtrl, loadCtrl, transCtrl, customSceneService);

            testRoot.SetActive(true);
            return new StartupHarness
            {
                Coordinator = coordinator,
                Splash = splashCtrl,
                Loading = loadCtrl,
                ProgressPresenter = presenter
            };
        }

        private sealed class StartupHarness
        {
            public StartupCoordinator Coordinator;
            public SplashScreenController Splash;
            public LoadingScreenController Loading;
            public LoadingProgressPresenter ProgressPresenter;
        }
    }
}
