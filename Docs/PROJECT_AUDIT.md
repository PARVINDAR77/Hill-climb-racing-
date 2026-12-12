# Project Audit — Hill Climb Race

**Audit Date:** 2026-12-05  
**Workspace:** `c:\Users\panja\Hill Climb Race`  
**Unity Version:** `6000.6.12f1 (ab2f669eaf9f)` (pinned; not modified)

---

## 1. System Purpose
Provide a verified baseline audit of the existing Unity project prior to Master Prompt gap-closure edits, identifying active packages, scenes, layers, scripts, assets, duplicates, and genuine remaining gaps.

## 2. Architecture & Environment Inspection

| Area | Verified Project State |
|---|---|
| **Unity Editor** | `6000.6.12f1 (ab2f669eaf9f)` |
| **Render Pipeline** | Universal Render Pipeline (`com.unity.render-pipelines.universal` `17.6.0`), 2D orthographic gameplay camera |
| **Input System** | New Unity Input System (`com.unity.inputsystem` `1.20.1`, `activeInputHandler: 1`) + `InputSystemUIAutoBinder` |
| **UI Stack** | Unity uGUI (`com.unity.ugui` `2.6.0`) + TextMeshPro + `SafeAreaController` + 9-slice sprite borders |
| **Enter Play Mode** | Domain Reload & Scene Reload disabled (`m_EnterPlayModeOptions: 3`); all static state reset via `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` |
| **Build Settings Scenes** | `0: Bootstrap.unity`, `1: MainMenu.unity`, `2: Gameplay.unity` (`GetStarted_Scene.unity` preserved disabled) |
| **Assemblies** | `HillRacing.Runtime` (`131` `.cs`), `HillRacing.Editor` (`9` `.cs`), `HillRacing.Tests.EditMode` (`24` `.cs`, `106` tests), `HillRacing.Tests.PlayMode` (`7` `.cs`, `21` tests) |
| **Content Assets** | `10` playable vehicles (`Vehicle_*.prefab` + `Vehicle_*.asset`), `6` playable biome stages (`Stage_*.asset`, `Terrain_*.asset`, `Environment_*.prefab`), `169` original PNG sprites, `21` original 16-bit PCM WAV audio files |
| **Application ID** | `com.apextrail.hillclimbrace` (`Apex Trail Studios` / `Hill Climb Race`, Version `1.0.0`, IL2CPP, ARM64, API 26+, Landscape) |

## 3. Physics Layers, Sorting Layers & Collision Matrix
- **Physics Layers (`ProjectSettings/TagManager.asset`):** `6: Ground`, `7: VehicleBody`, `8: VehicleWheel`, `9: Driver`, `10: Collectible`, `11: Hazard`, `12: Trigger`.
- **Sorting Layers:** `Default`, `Sky`, `Clouds`, `FarBackground`, `NearBackground`, `Environment`, `Terrain`, `Collectibles`, `Vehicle`, `Driver`, `Effects`, `Foreground`, `UI`.
- **Collision Matrix (`ProjectSettings/Physics2DSettings.asset`):** Wheels do not collide with their own chassis or driver; collectibles interact only with vehicle/driver triggers and ignore terrain; background decorations have no physics colliders.

## 4. Duplicate & Conflict Audit
- **Singletons / Services:** Single `AppBootstrapper` + static service locator `AppServices` (reset on `SubsystemRegistration`). Zero competing bootstrappers.
- **Per-Scene Infrastructure:** Audited `Bootstrap.unity`, `MainMenu.unity`, and `Gameplay.unity` — exactly `1` Camera, `1` AudioListener, and `1` EventSystem per scene.
- **GUID Uniqueness:** Audited `12,045+` project & PackageCache `.meta` files — `0` duplicate GUIDs and `0` dangling local `fileID` or missing external `guid` references across all `97` YAML scene/prefab/asset/material files.
- **No Unnecessary Duplication:** Rather than creating duplicate parallel scripts (`GameBootstrap.cs`, `GameplayManager.cs`, etc.), existing production systems (`AppBootstrapper.cs`, `GameplayController.cs`, `TerrainGenerator.cs`, `CollectibleSpawner.cs`, `SaveManager.cs`, etc.) were audited and extended cleanly.

## 5. Gaps Identified & Closed During Master Prompt Audit
1. **True `OutOfFuel` State & Coasting Recovery:** Added `Loading`, `OutOfFuel`, and `Results` states to `GameplayRunState` / `GameplayStateMachine`, added `VehicleController.SetEngineFuelAvailable(bool)` so zero fuel cuts engine throttle while preserving natural downhill momentum and allowing Fuel Can recovery back into `Playing`.
2. **Mobile Backgrounding Safety:** Added `OnApplicationPause` and `OnApplicationFocus` to `GameplayController` so Android/iOS backgrounding clears touch input and auto-pauses active runs.
3. **Engine Audio & Tire Skid Polish:** Updated `EngineAudioController` to scale pitch against upgraded `RuntimeStats.MaxForwardSpeed`, fade smoothly when fuel-stalled, and play cooldown-gated `SoundEffectId.TireSkid` under hard grounded braking; suppressed combustion exhaust puffs in `VehicleEffectsController` when out of fuel.
4. **Pause Audio Mute Helpers & HUD Toast Feedback:** Added `ToggleMusicMute()` / `ToggleSoundMute()` to `PauseMenuController` and `"OUT OF FUEL! COASTING..."` / `"FUEL RECOVERED!"` feedback in `GameplayHUD`.
5. **Automated Unity Editor Commands:** Added `Assets/_Game/Editor/HillRacingEditorTools.cs` providing `Tools/Hill Racing/Setup Gameplay`, `Validate Project`, `Create Vehicle`, and `Create Stage` safely and idempotently.
6. **Synchronized `Docs/` Suite:** Added all 15 requested documents under `Docs/` synced directly to verified codebase paths.

## 6. Dependencies, Scene Setup, Inspector Configuration & Integration
- Existing scenes and prefabs under `Assets/_Game/` are preserved intact with zero `.meta` GUID mutations.
- See `Docs/GAMEPLAY_ARCHITECTURE.md` and `Docs/DEPENDENCIES.md` for detailed system bindings.

## 7. Testing Instructions
1. Open Unity `6000.6.12f1` and press `Ctrl + R`.
2. Run `Tools → Hill Racing → Validate Project`.
3. Open **Window → General → Test Runner** and run **EditMode** (`106` tests) and **PlayMode** (`21` tests).

## 8. Known Limitations
- Interactive Unity Editor holds `Temp/UnityLockfile`, so Editor Test Runner and Unity Profiler runs remain `NOT VERIFIED` from CLI and require one-click verification inside Unity Editor.
- Release keystore credentials are intentionally omitted (`BLK-002`).
