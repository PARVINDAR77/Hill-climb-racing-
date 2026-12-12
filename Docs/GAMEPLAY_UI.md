# Gameplay UI & Menu System — Hill Climb Race

**Last Updated:** 2026-12-05

---

## 1. System Purpose
Provide a responsive, landscape, safe-area-aware mobile UI spanning startup splash/loading (`Bootstrap.unity`), main menu / vehicle & stage selection / garage / settings (`MainMenu.unity`), and clutter-free gameplay HUD, pedals, chrome analog gauges, pause menu, and results screen (`Gameplay.unity`).

## 2. Architecture
- **Event-Driven Updates:** `GameplayHUD` subscribes directly to `GameplayController` events (`RunStarted`, `RunStateChanged`, `FuelChanged`, `LowFuelWarning`, `RunCoinsChanged`, `DistanceUpdated`, `NewBestDistanceReached`, `StuntAwarded`, `MidAirFlipCompleted`, `DifficultyZoneEntered`, `GameOverPresented`) — zero polling in `Update` for score/coin/fuel labels.
- **Responsive Canvas & Safe Areas:** All canvases use `CanvasScaler` (`Scale With Screen Size`, `1920×1080` reference) plus `SafeAreaController` adapting to phone camera notches and `16:9`–`21:9` landscape screens.
- **True 9-Slice Styling:** Panels, cards, progress bars, and buttons use `spriteBorder` + `Image.Type.Sliced` (`m_Type: 1`) so borders stay crisp at any scale.
- **Unscaled UI Animations:** `UIAnimatorUtility` drives pause/gameover fade-ins using `Time.unscaledDeltaTime` so modals animate smoothly even when `Time.timeScale == 0`.

## 3. Script Responsibilities
- **Startup (`Bootstrap.unity`):** `SplashScreenController.cs`, `LoadingScreenController.cs`, `LoadingProgressPresenter.cs`, `LoadingTipsController.cs`, `LoadingBackgroundAnimator.cs`, `LoadingVehicleAnimator.cs`, `ScreenTransitionController.cs`, `SafeAreaController.cs`.
- **Main Menu (`MainMenu.unity`):** `MainMenuController.cs` (Home, clickable Vehicle/Stage showcase cards, `1.15 s` scenic Race Loading Overlay), `VehicleSelectionUI.cs`, `VehicleSelectionCardUI.cs`, `StageSelectionUI.cs`, `StageSelectionCardUI.cs`, `GarageUI.cs`, `UpgradeUI.cs`, `UpgradeCardUI.cs`, `SettingsUI.cs`.
- **Gameplay HUD (`Gameplay.unity`):**
  - `GameplayHUD.cs` — Central event binder and modal coordinator (including `OutOfFuel` / `Fuel Recovered` toast cues).
  - `FuelBarUI.cs` — Top-left fuel bar with smooth fill interpolation and low-fuel warning pulse.
  - `DistanceDisplayUI.cs` — Top-center current distance (`m`), best distance, and `NEW RECORD!` badge (gated `>= 50 m` on first run).
  - `CoinCounterUI.cs` — Run coin counter with punch animation.
  - `VehicleDashboardGaugesUI.cs` — Bottom-center chrome analog `RPM` & `BOOST` gauges + `KM/H` digital readout synced to upgraded `RuntimeStats`.
  - `StuntToastUI.cs` — Center animated notification banner stacking same-frame flip + air-time bonuses (`+1000 BACK FLIP!` + `+250 AIR TIME!`).
  - `PauseMenuController.cs` — Pause modal with Resume, Restart, Quick Settings (Music/SFX sliders + `ToggleMusicMute`/`ToggleSoundMute`), and Main Menu.
  - `GameOverUI.cs` — Results screen showing crash reason (`DRIVER DOWN!`, `VEHICLE OVERTURNED!`, `OUT OF FUEL!`, `OFF THE TRACK!`), distance, best distance, coins collected, stunt/distance bonus, total reward, New Record banner, Retry, Garage, and Main Menu (double-click protected via `actionConsumed`).

## 4. Dependencies
- `com.unity.ugui` `2.6.0`, TextMeshPro, `SafeAreaController`, `UIAnimatorUtility`, `AppServices`.

## 5. Scene Setup & Inspector Configuration
- `Gameplay.unity` `SafeArea` child order places `GameplayHUDRoot` last so `PauseMenu` and `GameOverPanel` modals always render cleanly above bottom touch pedals (`BUG-002`).
- Legacy dev telemetry overlays (`VehicleDebugPanel`, `TerrainDebugPanel`, `CameraEnvDebugPanel`, `DevelopmentReset`) are disabled by default (`m_IsActive: 0`, `BUG-008`).
- `Bootstrap.unity` `VehiclePresentation` draws `Shadow → Suspensions → DriverBody → VehicleBody → DriverHead → Wheels → Exhaust` with unified driver bounce (`BUG-014`).

## 6. Integration & Testing Instructions
- Prefabs live under `Assets/_Game/Prefabs/UI/` (`GameplayHUD`, `PauseMenu`, `GameOverPanel`, `VehicleControls`, `VehicleSelectionCard`, `StageSelectionCard`, `UpgradeCard`, `LoadingScreen`, `SplashScreen`).
- Test on `16:9`, `19.5:9`, and `20:9` Game View resolutions; verify zero overlapping HUD elements, responsive pedal push animations, pause sliders, and results breakdown.

## 7. Known Limitations
- Interactive Unity Play Mode UI verification remains `QA-001` (`NOT VERIFIED` from CLI), though core mobile layout and HUD rendering were confirmed on the user's Android phone prior to `BUG-014`.
