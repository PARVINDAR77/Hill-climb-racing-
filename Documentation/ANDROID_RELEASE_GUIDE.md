# Android Release Preparation Guide — Hill Climb Race

**Unity Version:** `6000.6.12f1 (ab2f669eaf9f)`  
**Configured Application ID:** `com.apextrail.hillclimbrace`  
**Configured Company / Product:** `Apex Trail Studios` / `Hill Climb Race`  
**Version / Version Code:** `1.0.0` / `1`

---

## 1. Current Android Configuration Status (`ProjectSettings/ProjectSettings.asset`)

| Setting | Configured Value | Status |
|---|---|---|
| Application Identifier | `com.apextrail.hillclimbrace` | **CONFIGURED** |
| Version / Bundle Version Code | `1.0.0` / `1` | **CONFIGURED** |
| Minimum Android API Level | API `26` (Android 8.0 Oreo) | **CONFIGURED** |
| Target Android API Level | `0` (Automatic — Highest Installed) | **CONFIGURED** (verify against current Google Play target API policy once Android SDK is installed) |
| Scripting Backend | **IL2CPP** (`1`) | **CONFIGURED** |
| Target Architecture | **ARM64** (`2`) | **CONFIGURED** |
| Orientation | Landscape Left & Landscape Right Only | **CONFIGURED** |
| Render Outside Safe Area | Enabled (`1`) with `SafeAreaController` UI | **CONFIGURED** |
| Texture Compression Override | ASTC 6×6 on all `_Game` textures/sprites | **CONFIGURED** |
| Android Build Support (`AndroidPlayer`) | Missing | **BLOCKED** |
| Android SDK / NDK / OpenJDK | Missing | **BLOCKED** |
| Release Keystore Signing | Not Configured | **BLOCKED** |

---

## 2. Step-by-Step Instructions to Unblock & Sign Release Build

### Step 1 — Install Android Build Support
1. Open **Unity Hub → Installs → `6000.6.12f1` → Gear Icon → Add Modules**.
2. Check **Android Build Support** AND expand its sub-items to verify **OpenJDK** and **Android SDK & NDK Tools** are checked.
3. Complete installation and reopen the project in Unity `6000.6.12f1`.

### Step 2 — Assign Application Icons in Player Settings
1. Open **Edit → Project Settings → Player → Android → Icon**.
2. Assign `Assets/_Game/Art/UI/Branding/SPR_UI_AppIcon.png` (`512×512`) as Default Icon and Adaptive Icon layers (replace with final studio trademark artwork before public store launch).
3. Use `Assets/_Game/Art/UI/Branding/SPR_UI_FeatureGraphic.png` (`1024×500`) as a provisional store feature graphic template.

### Step 3 — Configure Private Release Keystore (Never Commit to Source Control!)
1. Open **Edit → Project Settings → Player → Android → Publishing Settings → Keystore Manager**.
2. Create or select your studio's private `.keystore` stored **outside** the repository folder (e.g., `C:\Users\<user>\Keys\hillclimbrace.keystore`).
3. Set strong Keystore Password, Alias, and Alias Password locally inside Unity (or inject via secure CI environment variables).
4. Verify `.gitignore` excludes `*.keystore` and `*.jks`.

### Step 4 — Build & Verify on Physical Android Device
1. Run `Tools → Hill Racing → Build → Android Development APK` first.
2. Install via ADB (`adb install -r Builds/Android/Development/HillClimbRace-dev.apk`) and execute the full Manual QA Checklist (startup, menus, vehicle/stage unlocks, driving, multitouch pedals, safe area cutouts, pause/resume, restart, save persistence across app restart, airplane-mode offline play, 60 FPS check).
3. Increment `AndroidBundleVersionCode` for each Play Console upload and run `Tools → Hill Racing → Build → Android Release AAB`.
4. Verify current Google Play target API level and privacy/data-safety declarations directly in Google Play Console before publishing.

---

## 3. Store Listing Draft (Original Branding Placeholder)

- **Title:** Hill Climb Race *(customize with your studio's final trademarked title before publication)*
- **Short Description:** Climb endless hills across 6 wild worlds with 10 upgradeable physics vehicles — 100% offline!
- **Full Description:** Take control of 10 unique physics-driven vehicles across Countryside, Red Canyon Desert, Frozen Arctic, Lunar Crater, Sunset Highway, and Crystal Cave. Master bouncy suspension, land huge back flips and front flips, collect coins and fuel cans, upgrade your engine, suspension, tires, and drivetrain, and beat your best distance records — playable anywhere completely offline!
