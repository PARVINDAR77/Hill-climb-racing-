# Testing Checklist & Acceptance Criteria — Hill Climb Race

**Last Updated:** 2026-12-05

---

## 1. System Purpose
Provide an honest, auditable verification matrix covering static compilation, asset/YAML integrity, automated EditMode (`106`) and PlayMode (`21`) test suites, and manual Editor/Android device acceptance checks.

## 2. Automated Verification Summary

| Check | Scope | Status | Evidence |
|---|---|---|---|
| **Roslyn 5-Target Compile (`/warn:4 /warnaserror`)** | `HillRacing.Runtime` (`131` files), `HillRacing.Editor` (`9` files), `EditMode` (`24` files), `PlayMode.Editor` (`7` files), `PlayMode.Player` (`7` files) | **PASS** | `EXIT_CODE=0` across all 5 targets (`0` errors, `0` warnings) |
| **GUID Uniqueness & YAML Referential Integrity** | `12,045+` `.meta` GUIDs, `97` YAML scenes/prefabs/assets/materials | **PASS** | `0` duplicate GUIDs, `0` dangling local `fileID`, `0` unknown external `guid` |
| **Scene Single-Instance Infrastructure** | `Bootstrap.unity`, `MainMenu.unity`, `Gameplay.unity` | **PASS** | Exactly `1` Camera, `1` AudioListener, `1` EventSystem per scene |
| **1:1 Visual QA Composites** | All `10` vehicles, all `6` biome roads, `Bootstrap.unity` Loading Screen Jeep/Driver/Logo | **PASS** | Verified rendered pixel composites (`verify_all_10_vehicles_v2.png`, `verify_bootstrap_loading_final.png`) |
| **Unity Editor `Validate Project`** | `Tools → Hill Racing → Validate Project` | **NOT VERIFIED** | Requires interactive Unity Editor execution (`Temp/UnityLockfile` held by open Editor) |
| **Unity Test Runner — EditMode (`106` tests)** | `Assets/_Game/Tests/EditMode/*.cs` | **NOT VERIFIED** | Compiles cleanly; execute in Unity Test Runner |
| **Unity Test Runner — PlayMode (`21` tests)** | `Assets/_Game/Tests/PlayMode/*.cs` | **NOT VERIFIED** | Compiles cleanly; execute in Unity Test Runner |
| **Android APK Real-Device Playtest (Post `BUG-014` & Master Audit)** | Mobile build on user's Android phone | **NOT VERIFIED** | Prior build ran on user's phone; rebuild APK after `Ctrl + R` to verify `BUG-014` + `OutOfFuel` recovery |

## 3. Master Prompt Acceptance Criteria Checklist
- [ ] **NOT VERIFIED (Pending Editor/Device Run after latest edits):** Gameplay scene loads cleanly from `MainMenu` and `Bootstrap`.
- [ ] **NOT VERIFIED:** All 10 vehicles spawn cleanly with independent rotating wheels & responding suspension.
- [ ] **NOT VERIFIED:** Accelerator, Brake, Reverse, and Brake-priority simultaneous press work smoothly at balanced `BUG-014` speeds (`33–86 km/h`).
- [ ] **NOT VERIFIED:** Vehicle climbs hills, jumps crests naturally, rotates cleanly in air (Back/Front Flips), and lands cleanly.
- [ ] **NOT VERIFIED:** Terrain generates continuously with zero collider gaps across all 6 unique biome stages (`Countryside`, `Desert`, `Arctic`, `Moon`, `Highway`, `Cave`).
- [ ] **NOT VERIFIED:** Camera follows smoothly with left framing, speed look-ahead, jump zoom, zero rotation, and terrain floor clearance.
- [ ] **NOT VERIFIED:** Parallax backgrounds, clouds (including zero-cloud `Moon`/`Cave`), and grounded vegetation render cleanly.
- [ ] **NOT VERIFIED:** Fuel drains smoothly, cuts engine acceleration at `0` (`OutOfFuel`), coasts downhill, recovers back into `Playing` if a Fuel Can is reached, or ends run after stopping/grace period.
- [ ] **NOT VERIFIED:** Coins (`5, 10, 15, 50, 100`) collect exactly once and save without duplication on Game Over.
- [ ] **NOT VERIFIED:** Distance counter is monotonic, saves best distance per stage, and gates first-run `NEW RECORD!` cleanly.
- [ ] **NOT VERIFIED:** Stunt awards (Flips + Air Time) display stacked toasts and cancel on crash.
- [ ] **NOT VERIFIED:** Driver head collision, overturn, out-of-bounds, and out-of-fuel trigger Game Over once and transition cleanly to Results.
- [ ] **NOT VERIFIED:** Pause/Resume (including `Escape`, Pause button, and Android app backgrounding) freezes physics/audio and clears inputs.
- [ ] **NOT VERIFIED:** Retry cleanly resets vehicle, fuel, terrain, camera, collectibles, score, stunts, input, and `Time.timeScale`.
- [x] **PASS (Static + Composite Verified):** No missing script references, zero duplicate GUIDs, zero compilation errors, zero warnings, complete synchronized documentation.

## 4. Exact Execution Steps in Unity Editor
1. Switch to Unity `6000.6.12f1` and press `Ctrl + R` (reload open scenes if prompted).
2. Run **`Tools → Hill Racing → Validate Project`** and confirm `0 errors` in Console.
3. Open **Window → General → Test Runner** → run **EditMode** (`106` tests) and **PlayMode** (`21` tests).
4. Press **Play** (starts in `Bootstrap.unity` via `StartupScenePlayModeHook`) and playtest desktop controls (`D`/`A`/Arrows/`Escape`).
5. Run **`Tools → Hill Racing → Build → Android Development APK`**, install on Android phone, and verify mobile touch controls, `20:9` UI framing, speed tuning, `OutOfFuel` coasting recovery, and all 6 biomes + 10 vehicles.
