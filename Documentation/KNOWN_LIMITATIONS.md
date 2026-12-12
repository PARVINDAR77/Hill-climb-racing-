# Known Limitations & Honest Verification Boundaries — Hill Climb Race

**Last Updated:** 2026-12-04

This file documents all current technical boundaries, pending manual verification items, and provisional asset statuses transparently.

---

## 1. Environment & Toolchain Limitations

1. **Unity Editor Lockfile Active (`Temp/UnityLockfile`):**
   - Headless Unity batchmode (`Unity.exe -batchmode -runTests` and `-executeMethod BuildAutomation.*`) was not executed to avoid colliding with the active Unity Editor session.
   - As a result, all **102 EditMode tests**, **20 PlayMode tests**, **Unity Editor validators**, **Play Mode driving/physics feel**, **multi-aspect UI visual checks**, **Unity Profiler measurements**, and **Windows standalone build generation** are marked **`NOT VERIFIED`** until executed inside Unity `6000.6.12f1`.
   - All **167 C# source files** across all 4 assemblies (5 targets including PlayMode Player) were compiled cleanly (`0` errors, `0` warnings) via Unity `6000.6.12f1`'s bundled Roslyn compiler (`csc.dll /warn:4 /warnaserror`), and all **97 Unity YAML assets** passed static `fileID` + GUID integrity checks (`0` errors).
2. **Android Build Toolchain Not Installed:**
   - `AndroidPlayer`, Android SDK, Android NDK, and OpenJDK are absent on this workstation. Android APK/AAB generation and physical Android device testing remain **`BLOCKED`**.
3. **Release Signing Credentials Unavailable:**
   - No private keystore exists or was invented; release signing remains **`BLOCKED`** pending user keystore configuration.
4. **Git CLI Absent:**
   - `git` is not installed on PATH on this machine (`.gitignore` is prepared and maintained cleanly).

---

## 2. Content & Artwork Limitations (Provisional Original Assets)

1. **Provisional Procedural Cartoon Artwork (`150` PNGs):**
   - All 150 PNG sprites/textures (splash, 14-layer loading scene, 10 distinct vehicles, 6 stage biomes, collectibles, particles, HUD icons/buttons, app icon, feature graphic) are 100% original procedural vector/raster assets with clean silhouettes and outlines.
   - They are **functional provisional cartoon assets**, not final hand-illustrated commercial art; any asset can be replaced 1:1 in-place while preserving its `.meta` GUID.
2. **Provisional Procedural Audio (`21` WAVs):**
   - All 21 music loops, engine loops, gameplay SFX, and UI SFX are 100% original DSP-synthesized 16-bit PCM WAV clips; studio sound designers can swap individual `.wav` files in-place preserving `.meta` GUIDs.
3. **Physics Tuning Requires Interactive Play Mode Pass:**
   - All 10 vehicles and 6 stages carry distinct, mathematically bounded physics configurations (`VehicleConfig`, `TerrainConfig`, `StageConfig`, `UpgradeConfig`), but final "game feel" polish (wheelbase torque balance, Moon low-gravity jump height, Arctic slip curve) should be fine-tuned interactively inside Unity Play Mode.
4. **SpriteAtlas Packing Deferred to Editor Pass:**
   - Individual sprite ASTC 6×6 mobile compression overrides are configured; creating Unity `.spriteatlasv2` assets inside Unity Editor is recommended before final mobile store submission to further reduce draw calls.
