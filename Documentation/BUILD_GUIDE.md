# Build Guide — Hill Climb Race

**Unity Version:** `6000.6.12f1 (ab2f669eaf9f)`  
**Build Automation Script:** `Assets/_Game/Editor/BuildAutomation.cs`

---

## 1. Production Scene Build Order (`EditorBuildSettings.asset`)

| Index | Scene Path | Purpose |
|---:|---|---|
| `0` | `Assets/_Game/Scenes/Bootstrap.unity` | Persistent `AppBootstrapper`, `ContentCatalog`, `AudioManager`, Splash & Loading Screen |
| `1` | `Assets/_Game/Scenes/MainMenu.unity` | Main Menu, Vehicle Selection (10), Stage Selection (6), Garage Upgrades, Settings |
| `2` | `Assets/_Game/Scenes/Gameplay.unity` | Unified Endless Gameplay Loop, Physics, Terrain, Camera, Parallax, Collectibles, HUD, Pause, Game Over |

Development sandboxes (`VehiclePhysicsTest.unity`, `TerrainGenerationTest.unity`) are strictly excluded from production builds.

---

## 2. One-Click Unity Editor Build Menu

After refreshing (`Ctrl + R`) Unity `6000.6.12f1` and confirming `Tools → Hill Racing → Validate Full Game (Phases 1-15)` passes:

1. **Windows Development Build:**
   - Menu: `Tools → Hill Racing → Build → Windows Development Build`
   - Output: `Builds/Windows/HillClimbRace.exe`
   - Report: `Builds/BuildReports/BuildReport_StandaloneWindows64_<timestamp>.md`
2. **Android Development APK:**
   - Prerequisite: Install **Android Build Support** (+ SDK, NDK, OpenJDK) via Unity Hub for `6000.6.12f1`.
   - Menu: `Tools → Hill Racing → Build → Android Development APK`
   - Output: `Builds/Android/Development/HillClimbRace-dev.apk`
3. **Android Release AAB:**
   - Prerequisite: Android Build Support installed + private release keystore configured in `Project Settings → Player → Publishing Settings`.
   - Menu: `Tools → Hill Racing → Build → Android Release AAB`
   - Output: `Builds/Android/Release/HillClimbRace-release.aab`

---

## 3. CLI Batchmode Commands (When Unity Editor Is Closed)

```powershell
# Windows Development Build
& "C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe" `
  -batchmode -quit -projectPath "c:\Users\panja\Hill Climb Race" `
  -executeMethod HillRacing.Editor.BuildAutomation.BuildWindowsDevelopment `
  -logFile "Builds/BuildReports/unity_win_build.log"

# Android Development APK (requires Android Build Support installed)
& "C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe" `
  -batchmode -quit -projectPath "c:\Users\panja\Hill Climb Race" `
  -executeMethod HillRacing.Editor.BuildAutomation.BuildAndroidDevelopmentApk `
  -logFile "Builds/BuildReports/unity_android_dev_build.log"
```

---

## 4. Current Build Artifact Status (2026-12-04)

- **Windows Development Build (`Builds/Windows/HillClimbRace.exe`):** `NOT VERIFIED` (not generated while interactive Unity Editor holds `Temp/UnityLockfile`).
- **Android Development APK / Release AAB:** `BLOCKED` (`AndroidPlayer`, Android SDK, NDK, and OpenJDK are not installed on this workstation).
- Zero fake or placeholder build artifacts exist in `Builds/`.
