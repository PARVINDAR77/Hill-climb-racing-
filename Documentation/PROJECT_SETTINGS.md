# Project Settings — Hill Climb Race

**Unity Version:** `6000.6.12f1`  
**Status:** Baseline Phase 1 settings configured and documented.

---

## 1. Display & Platform Configuration (`ProjectSettings/ProjectSettings.asset`)

| Setting | Value | Rationale |
|---|---|---|
| `defaultScreenOrientation` | `4` (AutoRotation) | Supports both landscape orientations seamlessly |
| `allowedAutorotateToPortrait` | `0` (Disabled) | Game is strictly side-scrolling landscape |
| `allowedAutorotateToPortraitUpsideDown` | `0` (Disabled) | Game is strictly side-scrolling landscape |
| `allowedAutorotateToLandscapeLeft` | `1` (Enabled) | Supported landscape orientation |
| `allowedAutorotateToLandscapeRight` | `1` (Enabled) | Supported landscape orientation |
| `defaultScreenWidth` × `defaultScreenHeight` | `1920 × 1080` | Reference 16:9 landscape resolution (Windows dev & baseline) |
| `androidDefaultWindowWidth` × `Height` | `1920 × 1080` | Reference Android window dimensions |
| `androidRenderOutsideSafeArea` | `1` (Enabled) | Full-bleed sky/terrain behind notches while UI respects `Screen.safeArea` |
| `androidSupportedAspectRatio` | `1` (Custom: `1.0` to `2.4`) | Supports modern ultrawide phones (19.5:9, 20:9, 21:9) and tablets |
| `AndroidMinSdkVersion` | `26` (Android 8.0) | Baseline Android compatibility |
| `scriptingBackend.Android` | `1` (IL2CPP) | Required for 64-bit ARM64 Google Play builds |
| `AndroidTargetArchitectures` | `2` (ARM64) | Modern Android 64-bit target |
| Target Frame Rate | `60 FPS` (applied at runtime via `GameConfig` & `AppBootstrapper`) | Smooth 2D physics feel with controlled battery usage |
| VSync (`QualitySettings.vSyncCount`) | `0` (disabled in `QualitySettings.asset` & `GameConfig`) | Required so `Application.targetFrameRate` is honored on Windows/mobile |
| Screen Sleep | `SleepTimeout.NeverSleep` (configured via `GameConfig`) | Prevents screen dimming during continuous driving sessions |

### Manual Release Configuration Reminder
- `companyName` (`DefaultCompany`) and `applicationIdentifier` (`com.unity.template.get-started`) were preserved from the initial project template in Phase 1 and should be updated to the studio's real identifier (e.g., `com.<studio>.hillclimbrace`) before Phase 16 release builds.

---

## 2. Physics 2D Configuration (`ProjectSettings/Physics2DSettings.asset` & `TimeManager.asset`)

| Setting | Value | Status |
|---|---|---|
| `m_Gravity` | `(0, -9.81)` | Verified baseline (not final arcade vehicle tuning) |
| `Fixed Timestep` (`TimeManager.asset`) | `0.02` seconds (50 Hz) | Verified baseline |
| `Maximum Allowed Timestep` | `0.33333334` seconds | Default safety cap |
| `m_VelocityIterations` / `m_PositionIterations` | `8` / `3` | Default stable solver baseline |
| `m_AutoSimulation` | `1` (Enabled) | Standard Unity fixed-step simulation |
| `m_AutoSyncTransforms` | `0` (Disabled) | Recommended for performance |
| `m_LayerCollisionMatrix` | Custom symmetric 32-layer matrix | Configured in Phase 1 (see `LAYERS_AND_COLLISIONS.md`) |

### Future Physics Conventions (Planned — Phase 3+)
- All dynamic vehicle chassis, wheels, and driver `Rigidbody2D` components will use `RigidbodyInterpolation2D.Interpolate` to eliminate visual stutter between 50 Hz physics ticks and 60–120 Hz mobile displays.
- Vehicle physics tuning (gravity overrides, suspension spring frequency, damping, wheel friction, angular drag) is deferred to Phase 3.

---

## 3. Rendering & Editor Configuration

| Setting | Value | Notes |
|---|---|---|
| Render Pipeline | Universal Render Pipeline (URP) `17.6.0` | Preserved from existing project |
| Quality Profiles | `Mobile` (Android/iOS default) and `PC` (Standalone default) | Existing URP assets preserved (`Mobile_RPAsset`, `PC_RPAsset`) |
| Camera Projection | Orthographic (`orthographic: 1`, `orthographic size: 5`) | Configured on `Bootstrap`, `MainMenu`, and `Gameplay` cameras |
| Camera Post-Processing / Shadows | Disabled (`m_RenderPostProcessing: 0`, `m_RenderShadows: 0`) | Avoids unnecessary mobile GPU overhead on 2D scenes |
| Editor Default Behavior Mode | `1` (2D Mode in `EditorSettings.asset`) | New textures default to Sprite (2D & UI); new scenes default to 2D |
| Enter Play Mode Options | Enabled (`m_EnterPlayModeOptions: 3` — no Domain/Scene reload) | Fast Editor iteration; requires `SubsystemRegistration` static resets |
| Sprite Import Baseline | `100` Pixels Per Unit (PPU), Bilinear filtering, ASTC mobile compression | Detailed in `ART_GUIDELINES.md` |
| Active Input Handler | `1` (New Unity Input System `com.unity.inputsystem`) | Ready for Phase 3 touch + keyboard input |

---

## 4. Audio Conventions (Planned — Phase 14)

No `AudioManager` or `AudioMixer` asset is created in Phase 1. Future implementation in Phase 14 will follow this bus hierarchy and exposed parameter convention:

| Mixer Group | Exposed Parameter | Range (dB) | Purpose |
|---|---|---|---|
| `Master` | `MasterVolume` | `-80` to `0` | Global mute and volume control |
| `Music` (child of Master) | `MusicVolume` | `-80` to `0` | Menu and stage background music |
| `SFX` (child of Master) | `SfxVolume` | `-80` to `0` | Collectibles, crashes, stunts, impacts |
| `Engine` (child of SFX or Master) | `EngineVolume` | `-80` to `0` | Continuous vehicle engine loop and RPM pitch modulation |
| `UI` (child of Master) | `UiVolume` | `-80` to `0` | Button clicks, upgrade purchases, popups |

- `ProjectSettings/AudioManager.asset` retains Unity's mobile-friendly baseline (`m_DSPBufferSize: 1024`, `m_RealVoiceCount: 32`, `m_VirtualVoiceCount: 512`).
