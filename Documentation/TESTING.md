# Testing Strategy & Validation — Hill Climb Race

## 1. Automated Test Architecture

Unity Test Framework (`com.unity.test-framework` `1.8.0`, NUnit `2.1.0`) is installed transitively and compiled into `Library/ScriptAssemblies/`. Two dedicated test assemblies are configured under `Assets/_Game/Tests/`:

| Test Assembly | Path | Purpose | Test Fixtures (Phases 1–15) |
|---|---|---|---|
| `HillRacing.Tests.EditMode` | `Assets/_Game/Tests/EditMode/` | Pure C# logic, config validation, startup math, vehicle drive logic, terrain determinism/queries, camera/parallax math, gameplay FSM/fuel/distance/stunts/crash, economy/upgrades, save migration/recovery & Editor validators | Phases 1–5 (`19` fixtures, `85` tests) + `GameplayAndCollectiblesTests`, `DriverStuntCrashTests`, `EconomyAndUpgradeTests`, `SaveSystemTests`, `ContentAudioAndQualityTests` — **`102` EditMode tests across `24` fixtures** |
| `HillRacing.Tests.PlayMode` | `Assets/_Game/Tests/PlayMode/` | Unity lifecycle, startup flow, 2D vehicle physics, endless terrain streaming, camera/environment runtime, collectibles dedup, stage gravity restore, pause/resume, unlock persistence & audio manager | Phases 1–5 (`5` fixtures, `17` tests) + `CoreGameplayLoopPlayModeTests`, `MenuAndPersistencePlayModeTests` — **`20` PlayMode tests across `7` fixtures** |

In addition, six 1-click Editor menu validators and 3 build commands exist:
- `Tools → Hill Racing → Validate Phase 1..5` + **`Validate Full Game (Phases 1-15)`** (`Phase6To15Validators.cs`)
- `Tools → Hill Racing → Build → Windows Development Build / Android Development APK / Android Release AAB` (`BuildAutomation.cs`)

---

## 2. Phase 1 Verification Results (2026-12-04)

### 2.1 Executed CLI / Static Validations

| Check | Method | Result |
|---|---|---|
| `HillRacing.Runtime` C# compilation (9 files) | Unity `6000.6.12f1` bundled Roslyn `csc.dll` (`/warn:4`, `/langversion:9.0`) | **PASS** (0 errors, 0 warnings) |
| `HillRacing.Editor` C# compilation (1 file) | Unity `6000.6.12f1` bundled Roslyn `csc.dll` | **PASS** (0 errors, 0 warnings) |
| `HillRacing.Tests.EditMode` C# compilation (4 files) | Unity `6000.6.12f1` bundled Roslyn `csc.dll` | **PASS** (0 errors, 0 warnings) |
| `HillRacing.Tests.PlayMode` C# compilation (1 file) | Unity `6000.6.12f1` bundled Roslyn `csc.dll` | **PASS** (0 errors, 0 warnings) |
| Project-wide `.meta` GUID uniqueness | Scanned all 345 `.meta` files under `Assets/` | **PASS** (345/345 unique) |
| `Assets/_Game/` asset `.meta` completeness | Checked all 23 non-dotfile assets under `Assets/_Game/` | **PASS** (23/23 valid) |
| Scene & ScriptableObject GUID cross-references | Verified `GameConfig.asset`, `Bootstrap.unity`, `MainMenu.unity`, `Gameplay.unity`, `EditorBuildSettings.asset` | **PASS** (0 broken refs) |
| Single Orthographic Camera & AudioListener per scene | Parsed `Bootstrap.unity`, `MainMenu.unity`, `Gameplay.unity` | **PASS** (1 each, 0 duplicates) |
| Physics2D collision matrix symmetry & layer rules | Decoded 256-hex-char little-endian 32×32 bitmask | **PASS** (symmetric, all rules matched) |
| ProjectSettings orientation, resolution, gravity, timestep | Inspected `ProjectSettings.asset`, `TagManager.asset`, `Physics2DSettings.asset`, `TimeManager.asset`, `EditorSettings.asset` | **PASS** |

### 2.2 Checks Requiring Manual Unity Editor Execution

> **Why Not Executed via CLI:** `Temp\UnityLockfile` is currently locked by an open interactive Unity Editor instance on this workstation, preventing headless `Unity.exe -batchmode -runTests` execution.

| Check | Status | How to Execute |
|---|---|---|
| Unity Editor Asset Import & Package Resolution | **NOT VERIFIED** | Focus/reopen the project in Unity `6000.6.12f1` and confirm Console has 0 errors |
| `Tools → Hill Racing → Validate Phase 1 Foundation` | **NOT VERIFIED** | Run menu item in Unity Editor |
| EditMode Test Runner (13 tests) | **NOT VERIFIED** | Open `Window → General → Test Runner → EditMode → Run All` |
| PlayMode Test Runner (2 smoke tests) | **NOT VERIFIED** | Open `Window → General → Test Runner → PlayMode → Run All` |
| `Bootstrap.unity` Play Mode & auto-transition to `MainMenu.unity` | **NOT VERIFIED** | Open `Assets/_Game/Scenes/Bootstrap.unity`, press Play, verify `[HillRacing] Application initialized.` log and active scene becomes `MainMenu` |

### 2.3 Platform / Toolchain Validation

| Check | Status | Details |
|---|---|---|
| Android Build Support (`PlaybackEngines\AndroidPlayer`) | **BLOCKED** | Not installed for Unity `6000.6.12f1` (only `WebGLSupport` and `windowsstandalonesupport` are installed) |
| Android SDK | **BLOCKED** | Not installed (`ANDROID_HOME`/`ANDROID_SDK_ROOT` unset, `%LOCALAPPDATA%\Android\Sdk` absent) |
| Android NDK | **BLOCKED** | Not installed |
| OpenJDK | **BLOCKED** | Not installed (`JAVA_HOME` unset) |
| Android Build Execution | **BLOCKED** | Blocked until Android Build Support + SDK/NDK/OpenJDK are installed via Unity Hub |
| Git CLI (`git init` / status) | **BLOCKED** | `git` is not installed on PATH or standard Windows directories (`.gitignore` created) |

---

## 3. Phase 2 Verification Results (2026-12-04)

### 3.1 Executed CLI / Static Validations

| Check | Method | Result |
|---|---|---|
| `HillRacing.Runtime` compilation (22 files) | Unity `6000.6.12f1` bundled Roslyn `csc.dll` (`/warn:4 /nowarn:0649 /warnaserror`) | **PASS** (0 errors, 0 warnings) |
| `HillRacing.Editor` compilation (2 files) | Unity `6000.6.12f1` bundled Roslyn `csc.dll` (`/warn:4 /warnaserror`) | **PASS** (0 errors, 0 warnings) |
| `HillRacing.Tests.EditMode` compilation (8 files) | Unity `6000.6.12f1` bundled Roslyn `csc.dll` (`/warn:4 /warnaserror`) | **PASS** (0 errors, 0 warnings) |
| `HillRacing.Tests.PlayMode` compilation (2 files) | Unity `6000.6.12f1` bundled Roslyn `csc.dll` (`/warn:4 /warnaserror`) | **PASS** (0 errors, 0 warnings) |
| Project-wide `.meta` GUID uniqueness | Scanned all 392 `.meta` files under `Assets/` | **PASS** (392/392 unique) |
| YAML local `fileID` & external GUID validation | Parsed `Bootstrap.unity`, `LoadingVehicle.prefab`, `SplashScreen.prefab`, `LoadingScreen.prefab`, `LoadingScreenConfig.asset` | **PASS** (0 dangling IDs, 0 unknown GUIDs) |
| Single Camera, AudioListener & EventSystem in `Bootstrap.unity` | Static YAML inspection | **PASS** (1 each, 0 duplicates) |
| 24 PNG sprite files & Sprite `.meta` completeness | Verified non-zero PNG dimensions and valid Sprite `TextureImporter` metas | **PASS** (24/24 valid) |
| Off-engine visual composition check of generated sprites | Inspected individual sprites and rendered `1920×1080` layout composite in scratch | **PASS** (provisional art quality & alignment verified) |

### 3.2 Unity Editor & Device Checks Pending Manual Execution

| Check | Status | Reason / How to Verify |
|---|---|---|
| Unity Editor asset import & compilation | **NOT VERIFIED** | Open Unity Editor holds `Temp\UnityLockfile`; close & reopen project in Unity `6000.6.12f1` |
| `Tools → Hill Racing → Validate Phase 2 Splash & Loading` | **NOT VERIFIED** | Run in Unity Editor after reopening |
| EditMode Test Runner (26 tests) | **NOT VERIFIED** | Run in `Window → General → Test Runner → EditMode` (Windows App Control also blocked standalone PowerShell DLL loading) |
| PlayMode Test Runner (5 tests) | **NOT VERIFIED** | Run in `Window → General → Test Runner → PlayMode` |
| Runtime Play Mode visual & animation QA (`1920×1080`, `1280×720`, `2340×1080`, `2400×1080`, `2560×1600`, `1024×768`) | **NOT VERIFIED** | Test in Unity Game View / Device Simulator |
| Startup scenarios (first launch, repeated launch, fast/slow load, missing scene error + Retry, offline startup, background/resume) | **NOT VERIFIED** | Verify in Unity Editor Play Mode & Android device |
| Android device build & FPS profiling | **BLOCKED** | Android Build Support, SDK, NDK, and OpenJDK are not installed via Unity Hub |

---

## 4. Phase 3 Verification Results (2026-12-04)

### 4.1 Executed CLI / Static Validations

| Check | Method | Result |
|---|---|---|
| `HillRacing.Runtime` compilation (43 files) | Unity `6000.6.12f1` bundled Roslyn `csc.dll` (`/warn:4 /nowarn:0649 /warnaserror`) | **PASS** (0 errors, 0 warnings) |
| `HillRacing.Editor` compilation (3 files) | Unity `6000.6.12f1` bundled Roslyn `csc.dll` (`/warn:4 /nowarn:0649 /warnaserror`) | **PASS** (0 errors, 0 warnings) |
| `HillRacing.Tests.EditMode` compilation (12 files) | Unity `6000.6.12f1` bundled Roslyn `csc.dll` (`/warn:4 /nowarn:0649 /warnaserror`) | **PASS** (0 errors, 0 warnings) |
| `HillRacing.Tests.PlayMode` compilation (3 files — Editor & Player defines) | Unity `6000.6.12f1` bundled Roslyn `csc.dll` (`/warn:4 /nowarn:0649 /warnaserror`) | **PASS** (0 errors, 0 warnings) |
| Project-wide `.meta` GUID uniqueness | Scanned all 511 `.meta` files under `Assets/` | **PASS** (511/511 unique) |
| YAML local `fileID` & external GUID validation | Parsed all 15 `.unity`/`.prefab`/`.asset`/`.physicsMaterial2D` files under `Assets/_Game/` | **PASS** (0 dangling IDs, 0 unknown GUIDs, 0 integrity errors) |
| `EditorBuildSettings.asset` production safety check | Verified `VehiclePhysicsTest.unity` is excluded from production Build Settings | **PASS** |
| 11 Phase 3 PNG sprites & Sprite `.meta` completeness | Verified non-zero PNG dimensions and visually QA'd generated control sprites | **PASS** (11/11 valid) |

### 4.2 Unity Editor & Device Checks Pending Manual Execution

| Check | Status | Reason / How to Verify |
|---|---|---|
| Unity Editor asset import & compilation | **NOT VERIFIED** | Open Unity Editor holds `Temp\UnityLockfile`; close & reopen project in Unity `6000.6.12f1` |
| `Tools → Hill Racing → Validate Phase 3 Vehicle Physics` | **NOT VERIFIED** | Run in Unity Editor after reopening |
| EditMode Test Runner (53 tests total; 27 new in Phase 3) | **NOT VERIFIED** | Run in `Window → General → Test Runner → EditMode` |
| PlayMode Test Runner (11 tests total; 6 new in Phase 3) | **NOT VERIFIED** | Run in `Window → General → Test Runner → PlayMode` |
| Manual Gameplay Tests 1–14 & live physics tuning on `VehiclePhysicsTest.unity` | **NOT VERIFIED** | Play `Assets/_Game/Scenes/Development/VehiclePhysicsTest.unity` and verify `forwardMotorSpeedSign` + all 14 tests |
| Android device touch, multitouch, safe-area & 60 FPS profiling | **BLOCKED** | Android Build Support, SDK, NDK, and OpenJDK are not installed via Unity Hub |

---

## 5. Phase 4 Verification Results (2026-12-04)

### 5.1 Executed CLI / Static Validations

| Check | Method | Result |
|---|---|---|
| `HillRacing.Runtime` compilation (57 files) | Unity `6000.6.12f1` bundled Roslyn `csc.dll` (`/warn:4 /nowarn:0649 /warnaserror`) | **PASS** (0 errors, 0 warnings) |
| `HillRacing.Editor` compilation (4 files) | Unity `6000.6.12f1` bundled Roslyn `csc.dll` (`/warn:4 /nowarn:0649 /warnaserror`) | **PASS** (0 errors, 0 warnings) |
| `HillRacing.Tests.EditMode` compilation (16 files) | Unity `6000.6.12f1` bundled Roslyn `csc.dll` (`/warn:4 /nowarn:0649 /warnaserror`) | **PASS** (0 errors, 0 warnings) |
| `HillRacing.Tests.PlayMode` compilation (4 files — Editor & Player defines) | Unity `6000.6.12f1` bundled Roslyn `csc.dll` (`/warn:4 /nowarn:0649 /warnaserror`) | **PASS** (0 errors, 0 warnings) |
| Project-wide `.meta` GUID uniqueness | Scanned all 553 `.meta` files under `Assets/` | **PASS** (553/553 unique) |
| YAML local `fileID`, Material shader & external GUID validation | Parsed all 20 `.unity`/`.prefab`/`.asset`/`.mat`/`.physicsMaterial2D` files under `Assets/_Game/` | **PASS** (0 dangling IDs, 0 unknown GUIDs, 0 integrity errors; `Gameplay.unity.meta` GUID preserved) |
| Production `EditorBuildSettings.asset` check | Verified both `VehiclePhysicsTest.unity` and `TerrainGenerationTest.unity` excluded | **PASS** |
| Phase 4 countryside textures & visual QA | Inspected `TEX_TER_Countryside_Soil.png` (`512×512`) and polished `TEX_TER_Countryside_Grass.png` (`512×128`) | **PASS** (2/2 valid & visually QA'd) |

### 5.2 Unity Editor & Device Checks Pending Manual Execution

| Check | Status | Reason / How to Verify |
|---|---|---|
| Unity Editor asset import & compilation of Phase 4 additions | **NOT VERIFIED** | Open Unity Editor holds `Temp\UnityLockfile`; refresh/reopen project in Unity `6000.6.12f1` |
| `Tools → Hill Racing → Validate Phase 4 Endless Terrain` | **NOT VERIFIED** | Run in Unity Editor |
| EditMode Test Runner (72 tests total; 19 new in Phase 4) | **NOT VERIFIED** | Run in `Window → General → Test Runner → EditMode` |
| PlayMode Test Runner (15 tests total; 4 new in Phase 4) | **NOT VERIFIED** | Run in `Window → General → Test Runner → PlayMode` |
| Manual Gameplay Tests 1–12 & Unity Profiler check on `Gameplay.unity` | **NOT VERIFIED** | Play `Assets/_Game/Scenes/Gameplay.unity` and verify driving, chunk seams, reverse driving, restart & Profiler timings |
| Android device build & 60 FPS terrain profiling | **BLOCKED** | Android Build Support, SDK, NDK, and OpenJDK not installed via Unity Hub |

---

## 6. Phase 5 Verification Results (2026-12-04)

### 6.1 Executed CLI / Static Validations

| Check | Method | Result |
|---|---|---|
| `HillRacing.Runtime` compilation (73 files) | Unity `6000.6.12f1` bundled Roslyn `csc.dll` (`/warn:4 /nowarn:0649 /warnaserror`) | **PASS** (0 errors, 0 warnings) |
| `HillRacing.Editor` compilation (5 files) | Unity `6000.6.12f1` bundled Roslyn `csc.dll` (`/warn:4 /nowarn:0649 /warnaserror`) | **PASS** (0 errors, 0 warnings) |
| `HillRacing.Tests.EditMode` compilation (19 files) | Unity `6000.6.12f1` bundled Roslyn `csc.dll` (`/warn:4 /nowarn:0649 /warnaserror`) | **PASS** (0 errors, 0 warnings) |
| `HillRacing.Tests.PlayMode` compilation (5 files — Editor & Player defines) | Unity `6000.6.12f1` bundled Roslyn `csc.dll` (`/warn:4 /nowarn:0649 /warnaserror`) | **PASS** (0 errors, 0 warnings) |
| Project-wide `.meta` GUID uniqueness | Scanned all 611 `.meta` files under `Assets/` | **PASS** (611/611 unique, 0 duplicates) |
| YAML local `fileID`, prefab & external GUID validation | Parsed all 24 `.unity`/`.prefab`/`.asset`/`.mat`/`.physicsMaterial2D` files under `Assets/_Game/` | **PASS** (0 dangling IDs, 0 unknown GUIDs, 0 integrity errors; `Gameplay.unity.meta` GUID `1a2b3c4d5e6f40018a1b2c3d4e5f0016` preserved) |
| Single Camera, AudioListener & EventSystem + zero `DevelopmentFollowCamera` in `Gameplay.unity` | Static YAML inspection of `Gameplay.unity` and `Environment_Countryside.prefab` (0 colliders) | **PASS** |
| Phase 5 countryside sprites & visual QA | Verified all 16 PNG files (`100` PPU, ASTC 6×6 mobile overrides, pivots, Repeat U / Clamp V on tileable layers) and visually inspected silhouette/seamless quality | **PASS** (16/16 valid & visually QA'd) |

### 6.2 Unity Editor & Device Checks Pending Manual Execution

| Check | Status | Reason / How to Verify |
|---|---|---|
| Unity Editor asset import & compilation of Phase 5 additions | **NOT VERIFIED** | Open Unity Editor holds `Temp\UnityLockfile`; refresh (`Ctrl + R`) or reopen project in Unity `6000.6.12f1` |
| `Tools → Hill Racing → Validate Phase 5 Camera & Environment` | **NOT VERIFIED** | Run in Unity Editor |
| EditMode Test Runner (85 tests total; 13 new in Phase 5) | **NOT VERIFIED** | Run in `Window → General → Test Runner → EditMode` |
| PlayMode Test Runner (17 tests total; 2 new in Phase 5) | **NOT VERIFIED** | Run in `Window → General → Test Runner → PlayMode` |
| Manual Gameplay Camera, Parallax, Multi-Aspect (`4:3`, `16:9`, `16:10`, `19.5:9`, `20:9`, `21:9`) & Unity Profiler checks on `Gameplay.unity` | **NOT VERIFIED** | Play `Assets/_Game/Scenes/Gameplay.unity` in Unity Game View / Device Simulator and check Profiler frame timings & GC allocations |
| Android device build, safe-area cutout & 60 FPS environment profiling | **BLOCKED** | Android Build Support, SDK, NDK, and OpenJDK not installed via Unity Hub |

---

## 7. Phases 6–15 Master Verification Results (2026-12-04)

| Check | Method | Result |
|---|---|---|
| `HillRacing.Runtime` (`129` files) | Unity `6000.6.12f1` Roslyn `csc.dll /warn:4 /warnaserror` | **PASS** (0 errors, 0 warnings) |
| `HillRacing.Editor` (`7` files) | Unity `6000.6.12f1` Roslyn `csc.dll /warn:4 /warnaserror` | **PASS** (0 errors, 0 warnings) |
| `HillRacing.Tests.EditMode` (`24` files, `102` tests) | Unity `6000.6.12f1` Roslyn `csc.dll /warn:4 /warnaserror` | **PASS** (0 errors, 0 warnings) |
| `HillRacing.Tests.PlayMode` Editor & Player builds (`7` files, `20` tests) | Unity `6000.6.12f1` Roslyn `csc.dll /warn:4 /warnaserror` | **PASS** (0 errors, 0 warnings) |
| Project + Package GUID uniqueness | Scanned `12,018` `.meta` GUIDs | **PASS** (`0` duplicates) |
| YAML local `fileID`, prefab, scene & config integrity | Parsed all `97` YAML assets under `Assets/_Game/` | **PASS** (`0` dangling IDs, `0` unknown GUIDs) |
| Single Camera / AudioListener / EventSystem across `Bootstrap`, `MainMenu`, `Gameplay` | Static YAML inspection | **PASS** (`1 / 1 / 1` each) |
| Unity Editor Test Runner (`102` EditMode + `20` PlayMode), Play Mode QA & Profiler | Requires interactive Unity Editor (`Temp/UnityLockfile` held) | **NOT VERIFIED** |
| Android APK/AAB Build & Physical Android Device QA | Missing Android Build Support/SDK/NDK/OpenJDK & keystore | **BLOCKED** |
