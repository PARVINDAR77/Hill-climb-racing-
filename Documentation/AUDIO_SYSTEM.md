# Audio & Visual Effects System — Hill Climb Race

**Status:** Implemented (Phase 13)  
**Primary Scripts:** `AudioConfig.cs`, `AudioManager.cs`, `SoundEffectPlayer.cs`, `EngineAudioController.cs`, `ParticlePool.cs`, `VehicleEffectsController.cs`, `QualitySettingsController.cs`, `UIAnimatorUtility.cs`  
**Config Asset:** `Assets/_Game/ScriptableObjects/Configuration/AudioConfig_Default.asset`

---

## 1. Audio Architecture

- **`AudioManager`** persists across scene transitions under `AppBootstrapper` (`AppServices.Audio`), managing:
  - Dedicated looping `MusicVoice` (`AudioSource`) with automatic pause ducking (`0.35×` volume when gameplay is paused).
  - Pooled **`SoundEffectPlayer`** (`10` reusable `AudioSource` voices — zero runtime `AudioSource` allocations) with configurable per-SFX volume scale and pitch randomization.
  - Independent `MusicVolume` and `SfxVolume` sliders synchronized directly with `SaveManager.Data.settings`.
- **`EngineAudioController`** drives seamless looping engine audio (`ENG_Combustion_Loop.wav` or `ENG_Electric_Loop.wav` for `Vehicle_ElectricBuggy`) with smoothed pitch (`EnginePitchBase` → `EnginePitchMax`) and load-responsive volume reacting to speed, throttle, braking, and airborne revving.

---

## 2. Original Procedural Audio Inventory (21 WAV Clips)

All 21 audio clips under `Assets/_Game/Audio/` are 100% original 16-bit PCM `22050 Hz` mono WAV files generated procedurally (zero copyrighted audio):
- **Music (`Streaming`):** `MUS_MainMenu.wav`, `MUS_Countryside.wav`, `MUS_DesertArctic.wav`, `MUS_MoonCave.wav`.
- **Engines (`DecompressOnLoad`):** `ENG_Combustion_Loop.wav`, `ENG_Electric_Loop.wav`.
- **Gameplay SFX (`DecompressOnLoad`):** `SFX_CoinCollect`, `SFX_FuelCollect`, `SFX_EngineStart`, `SFX_TireSkid`, `SFX_SuspensionImpact`, `SFX_LandingImpact`, `SFX_Crash`, `SFX_NewRecord`, `SFX_GameOver`, `SFX_LowFuelWarning`, `SFX_StuntBonus`.
- **UI SFX (`DecompressOnLoad`):** `UI_ButtonPress`, `UI_UpgradePurchase`, `UI_UnlockFanfare`, `UI_ErrorBuzz`.

---

## 3. Pooled Visual Effects & UI Animations

- **`ParticlePool`** manages up to `72` pooled `SpriteRenderer` particles (`SortingLayer = Effects`) for tire dust (tinted per stage via `StageConfig.SurfaceDustTint`), exhaust smoke (suppressed on Electric Buggy), landing dust bursts, coin sparkles, fuel pickup glows, and crash bursts.
- Emission counts automatically scale with `QualitySettingsController` (`Low = 0.40×`, `Medium = 0.75×`, `High = 1.00×`) to protect mobile fill-rate and frame rate.
- **`UIAnimatorUtility`** provides unscaled-time (`Time.unscaledDeltaTime`) punch-scale and panel fade-in animations for coin counters, upgrade cards, new-record badges, pause menus, and game-over modals without blocking rapid player taps.
