# Studio Splash Screen — Hill Climb Race

**Status:** Implemented in Phase 2  
**Prefab:** `Assets/_Game/Prefabs/UI/SplashScreen.prefab`  
**Scene Instance:** `Bootstrap.unity` → `StartupCanvas/SplashScreen`  
**Controller:** `Assets/_Game/Scripts/UI/Loading/SplashScreenController.cs`

---

## 1. Visual Identity & Branding

- **Studio Name (Original Placeholder Branding):** **Apex Trail Studios** (`Assets/_Game/Art/UI/Branding/SPR_UI_StudioLogo.png`, `1024 × 1024`, transparent PNG).
- **Originality Compliance:** 100% original procedural vector emblem (stylized twin mountain peaks inside a warm amber ring with a winding golden trail). Contains zero Fingersoft or third-party trademarks.
- **Presentation:** Full-screen dark slate backdrop (`#121826`), centered `StudioLogo` (`520 × 520` reference pixels, `preserveAspect = true`), zero clutter, zero buttons, and zero extraneous text.
- **Unity Engine Splash Screen:** `ProjectSettings/ProjectSettings.asset` retains Unity's license-governed engine splash settings untouched (`m_ShowUnitySplashScreen: 1`). Our studio splash plays smoothly immediately after Unity hands control to `Bootstrap.unity`.

---

## 2. Hierarchy (`SplashScreen.prefab`)

```text
SplashScreen (RectTransform stretch full-screen, CanvasGroup, SplashScreenController)
├── Background (Full-screen solid color Image, raycastTarget = true)
└── StudioLogo (Centered 520×520 Image, preserveAspect = true, raycastTarget = false)
```

---

## 3. Animation & Timing Configuration (`LoadingScreenConfig.asset`)

All timings are configurable via `Assets/_Game/ScriptableObjects/Configuration/LoadingScreenConfig.asset` and run on `Time.unscaledDeltaTime`:

| Parameter | Default | Behaviour |
|---|---|---|
| `splashFadeInDuration` | `0.4 s` | Smoothstep alpha fade from `0 -> 1` |
| `splashVisibleDuration` | `0.8 s` | Clean full-opacity hold |
| `splashFadeOutDuration` | `0.4 s` | Smoothstep alpha fade from `1 -> 0` |
| `splashStartScale` → `splashEndScale` | `0.92` → `1.02` | Subtle continuous scale drift across the full splash duration |
| `splashBackgroundColor` | `#121826` | Applied dynamically from config at startup |
| `studioLogoAudioClip` | `null` (optional) | Plays once via `AudioSource.PlayOneShot` if assigned; silent when unassigned |

---

## 4. Lifecycle & Transition

1. `AppBootstrapper` initializes core services and invokes `StartupCoordinator.BeginStartup()`.
2. `StartupCoordinator` sets `AppServices.GameState` to `GameState.Splash` and runs `SplashScreenController.PlaySplashRoutine(loadingConfig, startupAudioSource)`.
3. Upon completion, `SplashScreenController` hides itself (`HideImmediate()`) and raises `SplashCompleted`.
4. `StartupCoordinator` fades cleanly through `ScreenTransitionController` into `LoadingScreenController`.
5. If a recoverable startup error occurs and the player clicks **Retry**, `StartupCoordinator.RetryStartup()` skips replaying the studio splash (`skipSplash: true`) and goes straight to retrying loading.
