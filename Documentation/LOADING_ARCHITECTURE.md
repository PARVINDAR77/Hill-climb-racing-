# Loading Architecture & Async Startup Lifecycle

**Status:** Implemented in Phase 2  
**Assemblies:** `HillRacing.Runtime`, `HillRacing.Editor`, `HillRacing.Tests.EditMode`, `HillRacing.Tests.PlayMode`

---

## 1. End-to-End Startup Flow

```text
Application Launch (Bootstrap.unity — Build Index 0)
  └── AppBootstrapper.Awake() [Execution Order -100]
        ├── Duplicate guard (destroys any duplicate AppBootstrapper)
        ├── DontDestroyOnLoad(ApplicationRoot)
        └── Validate GameConfig.asset -> apply 60 FPS, VSync=0, SleepTimeout -> AppServices.Initialize(...)
  └── AppBootstrapper.Start()
        └── Delegates to StartupCoordinator.BeginStartup()
              ├── 1. Guard against duplicate startup & validate prerequisites (LoadingScreenConfig + AppServices)
              ├── 2. GameState.Splash -> SplashScreenController.PlaySplashRoutine()
              ├── 3. ScreenTransitionController.FadeToBlack (half transition)
              ├── 4. GameState.Loading -> LoadingScreenController.Show() + Stage 1 (15% App Init)
              ├── 5. ScreenTransitionController.FadeFromBlack (half transition)
              ├── 6. Validate Services & Target Scene ("MainMenu") -> Stage 2 (15% Services)
              ├── 7. SceneLoadingService.BeginLoadAsync("MainMenu", holdActivation: true) -> Stage 3 (65% Scene Prep)
              │        └── Poll real AsyncOperation.progress (0..0.9 normalized to 0..1)
              ├── 8. Wait short minimumLoadingDuration (0.6s) + smooth bar to 100% -> Stage 4 (5% Finalization)
              ├── 9. Fade out audio (if any) & ScreenTransitionController.FadeToBlack
              ├── 10. SceneLoadingService.ActivateLoadedScene() (allowSceneActivation = true)
              └── 11. MainMenu becomes active -> GameState.MainMenu -> release temporary Bootstrap UI references
```

> **Backward Compatibility:** When `AppBootstrapper.startupCoordinator` is `null` (such as in Phase 1's isolated `AppBootstrapperSmokeTests`), `AppBootstrapper` preserves its Phase 1 standalone initialization behavior without breaking any Phase 1 tests.

---

## 2. Bootstrap Scene Hierarchy (`Assets/_Game/Scenes/Bootstrap.unity`)

```text
Bootstrap.unity (72 GameObjects)
├── Main Camera (Orthographic, AudioListener, URP UniversalAdditionalCameraData)
├── EventSystem (EventSystem, InputSystemUIInputModule — auto-assigns default UI actions)
├── ApplicationRoot (AppBootstrapper, StartupCoordinator, AudioSource [optional])
└── StartupCanvas (Screen Space Overlay, CanvasScaler 1920×1080 Match 0.5, GraphicRaycaster)
    ├── SplashScreen (SplashScreenController, CanvasGroup)
    │   ├── Background
    │   └── StudioLogo
    ├── LoadingScreen (LoadingScreenController, CanvasGroup)
    │   ├── BackgroundLayers (LoadingBackgroundAnimator)
    │   │   ├── Sky, Sun, FarClouds (Cloud_1..4)
    │   │   ├── FarMountains (A/B), NearMountains (A/B), NearHills (A/B)
    │   │   ├── TreesAndBushes (Tree_1..4, Bush_1..3)
    │   │   └── Terrain (A/B), Grass (A/B)
    │   ├── VehiclePresentation (LoadingVehicleAnimator)
    │   │   ├── Shadow, DriverBody, DriverHead, VehicleBody
    │   │   ├── RearSuspension, FrontSuspension, RearWheel, FrontWheel
    │   │   └── Exhaust (ExhaustPuff_0..2)
    │   ├── ForegroundDecoration (ForegroundTuft_1..2)
    │   ├── SafeArea (SafeAreaController)
    │   │   ├── GameLogo (CanvasGroup)
    │   │   ├── LoadingDock (LoadingLabel, ProgressBar [LoadingProgressPresenter], ProgressPercentage, GameplayTip [LoadingTipsController])
    │   │   └── VersionText
    │   └── ErrorPanel (ErrorCard, ErrorTitle, ErrorMessage, RetryButton)
    └── TransitionOverlay (ScreenTransitionController, CanvasGroup)
```

---

## 3. Script Responsibilities

| Script | Namespace | Responsibility |
|---|---|---|
| `LoadingScreenConfig.cs` | `HillRacing.Configuration` | ScriptableObject holding branding sprites, timings, stage weights, animation speeds, tips, status/error copy, optional audio, and `Validate()` |
| `StartupProgressCalculator.cs` | `HillRacing.Core.Startup` | Pure C# weighted progress math: normalizes Unity's `0..0.9` async range to `0..1`, clamps `[0, 1]`, guarantees monotonic non-decreasing display, blocks premature `100%` |
| `IAsyncSceneOperation.cs` | `HillRacing.Core.Startup` | Abstraction over `UnityEngine.AsyncOperation` (`UnityAsyncSceneOperation`) enabling deterministic EditMode and PlayMode testing |
| `SceneLoadingService.cs` | `HillRacing.Core.Startup` | Wraps `ISceneLoader`; validates target scene, runs real `LoadSceneAsync` with controlled `allowSceneActivation`, prevents duplicate concurrent loads, reports errors |
| `StartupCoordinator.cs` | `HillRacing.Core.Startup` | Orchestrates deterministic startup sequence, duplicate guard, error recovery/retry, audio fade, and post-activation resource reference release |
| `SplashScreenController.cs` | `HillRacing.UI.Loading` | Animates studio logo fade-in, subtle scale drift, hold, and fade-out using unscaled time |
| `LoadingScreenController.cs` | `HillRacing.UI.Loading` | Controls loading screen visibility, status text dot animation, logo entrance animation, version label, and Error Panel / Retry wiring |
| `LoadingProgressPresenter.cs` | `HillRacing.UI.Loading` | Drives horizontal `Image.fillAmount` and zero-allocation cached `"0%".."100%"` percentage text via `StartupProgressCalculator` |
| `LoadingBackgroundAnimator.cs` | `HillRacing.UI.Loading` | Smooth unscaled-time seamless scrolling of clouds, sun, parallax ridges, props, dirt, grass, and foreground tufts |
| `LoadingVehicleAnimator.cs` | `HillRacing.UI.Loading` | Visual-only Jeep chassis bounce, ground-synced wheel spin, suspension stretch, lagged driver head/torso bob, shadow scaling, and pooled exhaust puffs |
| `SafeAreaController.cs` | `HillRacing.UI.Loading` | Applies `Screen.safeArea` to `RectTransform` anchors only when screen metrics or orientation change |
| `ScreenTransitionController.cs` | `HillRacing.UI.Loading` | Smoothstep unscaled-time fade-to-black / fade-from-black overlay with raycast blocking during transitions |
| `LoadingTipsController.cs` | `HillRacing.UI.Loading` | Smooth fading tip carousel backed by `GameplayTipEntry[]` localization-ready entries |
| `Phase2StartupValidator.cs` | `HillRacing.Editor` | Menu tool `Tools → Hill Racing → Validate Phase 2 Splash & Loading` validating Phase 1 + Phase 2 config, 24 sprites, and 3 prefabs |

---

## 4. Real Asynchronous Loading & Anti-Deadlock Guarantees

- Uses Unity's real `SceneManager.LoadSceneAsync(targetScene, LoadSceneMode.Single)` via `ISceneLoader` + `SceneLoadingService`.
- Sets `allowSceneActivation = false` during preparation so Unity loads scene assets asynchronously up to `progress == 0.9f` without freezing the UI.
- Normalizes `0..0.9 -> 0..1` via `StartupProgressCalculator.NormalizeUnitySceneProgress`.
- Stage weights default to `15%` App Init, `15%` Required Configuration & Services, `65%` `MainMenu` Async Load, `5%` Finalization (all configurable and validated to sum to `1.0`).
- Bounded completion wait (`maxCompletionWait = 2.0f`) ensures the smooth progress bar can never deadlock scene activation even under extreme frame spikes.
- `SceneLoadingService.Reset()` ensures any pending `AsyncOperation` has `allowSceneActivation = true` before disposal so Unity's background scene queue cannot stall.

---

## 5. Error Handling & Safe Retry

Handled failure scenarios:
- Missing or invalid `LoadingScreenConfig.asset`
- Missing or disabled target scene (`MainMenu` not in Build Settings)
- Uninitialized `AppServices` or null `ISceneLoader`
- Missing `LoadingScreenController` reference
- Duplicate `BeginStartup()` or `BeginLoadAsync()` calls (logged as warnings and safely ignored)

On failure:
- Detailed diagnostic reason is logged via `GameLogger.Error(...)`.
- Player sees only a clean, friendly message inside `ErrorPanel` with a **Retry** button.
- `LoadingScreenController.ShowError` stops animations and does not claim 100% completion.
- Clicking **Retry** calls `StartupCoordinator.RetryStartup()`, which resets `SceneLoadingService` cleanly and re-runs loading without creating duplicate `AppBootstrapper` or `StartupCoordinator` instances.
