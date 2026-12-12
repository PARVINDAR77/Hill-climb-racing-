# Known Issues & Release Blockers — Hill Climb Race

**Last Updated:** 2026-12-05

---

## 1. System Purpose
Track every open release blocker, pending verification item, and intentionally deferred scope item so nothing is silently hidden or falsely marked verified.

## 2. Open Blockers & Verification Items

| ID | Severity | Status | Description | Next Action |
|---|---|---|---|---|
| **BLK-002** | **High (Release Blocker)** | **BLOCKED** | Android Release `.aab` signing keystore credentials are intentionally not committed or fabricated. | Configure studio keystore in **Project Settings → Player → Publishing Settings** before running `Tools → Hill Racing → Build → Android Release AAB`. |
| **QA-001** | **High (Verification Pending)** | **NOT VERIFIED** | Interactive Unity Editor holds `Temp/UnityLockfile`, preventing CLI batchmode Test Runner and Profiler runs. | In Unity Editor: press `Ctrl + R`, run `Tools → Hill Racing → Validate Project`, run **Test Runner** (`106` EditMode + `21` PlayMode), capture Unity Profiler baseline, and rebuild Android APK. |

## 3. Recently Resolved Issues (Summary — Full History in `Documentation/BUG_TRACKER.md`)
- **`BLK-001` (RESOLVED):** Windows Smart App Control (`0x800711C7`) block on `AndroidPlayer\NiceIO.dll` resolved by user; Android APK built & deployed to phone.
- **`BUG-014` (PASS Static/Visual):** Rebalanced all 10 vehicle speeds (`33–86 km/h`) and upgrade scaling (`1.62×` speed, `0.24×` traction assist); fixed `Bootstrap.unity` Loading Screen Jeep driver head/neck alignment, suspension layer order, wheel centering, and `20:9` logo clearance.
- **`BUG-013` (PASS Static/Visual):** Wired all 5 unlockable stages to unique biome Soil/Cap materials, fixed zero-cloud Moon/Cave environment validation, and upgraded all 9 unlockable vehicle prefabs with original AAA 2D cartoon bodies, scaled treaded wheels, and level anchors.
- **`BUG-012` (PASS Static):** Removed motor-speed choke across all 10 vehicles, enabled 4x4 Jeep & responsive flip/stunt loop, tuned Easy/Medium/Hard progressive terrain, and implemented 5 embossed coin tiers (`5, 10, 15, 50, 100`).
- **Master Prompt Audit Closures (PASS Static):** Added `Loading`, `OutOfFuel`, and `Results` states with real zero-fuel engine cutoff + downhill Fuel Can recovery, mobile background auto-pause, upgraded/stalled engine pitch + tire skid SFX, pause mute toggles, and 4 idempotent Editor automation commands (`HillRacingEditorTools.cs`).

## 4. Intentional v1.0 Scope Boundaries
- Offline-only single-player game (no multiplayer, ads, IAP, or cloud save in v1.0).
- Handcrafted spline terrain editor window and SpriteAtlas bundling are optional post-v1.0 enhancements.
