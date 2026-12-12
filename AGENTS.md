# AGENTS.md — Persistent Instructions for AI Agents & Contributors

Every future development phase **MUST** read this file before inspecting or modifying the project.

## 1. Project Objective & Current Development Phase

Build a production-ready, offline-first, 2D side-scrolling physics hill racing game inspired by Hill Climb Racing, targeting Android (primary), iOS (secondary), and Windows (development testing). All artwork, branding, audio, and source code must be 100% original.

- **Current Development Phase:** **Phases 1–15 Implemented & Compile/Static-Verified** (see `Documentation/PROGRESS.md` and `Documentation/FINAL_IMPLEMENTATION_REPORT.md`). Pending manual Unity Editor Play Mode / Test Runner (`102` EditMode + `20` PlayMode) verification and Android Build Support toolchain installation.
- **Configured Application Identifier:** `com.apextrail.hillclimbrace` (`Apex Trail Studios` / `Hill Climb Race`, Version `1.0.0`, IL2CPP, ARM64, API 26+, Landscape-only).

## 2. Unity Version & Environment Rules

- **Pinned Unity Version:** `6000.6.12f1 (ab2f669eaf9f)`.
- Do **NOT** upgrade or downgrade Unity without explicit user approval.
- **Active Render Pipeline:** Universal Render Pipeline (URP) `17.6.0` (with 2D orthographic cameras). Do **NOT** migrate away from URP unnecessarily.
- **Enter Play Mode Options:** Domain Reload and Scene Reload are disabled in `ProjectSettings/EditorSettings.asset` (`m_EnterPlayModeOptions: 3`). Every static field introduced in runtime code **MUST** be reset via `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`.
- **Active Input Handler:** `activeInputHandler: 1` (New Unity Input System `com.unity.inputsystem` `1.20.1`). Do **NOT** rely on legacy `UnityEngine.Input` unless explicitly dual-enabled and approved.

## 3. Non-Negotiable Safety Rules

1. **Inspect before modifying:** Always inspect existing scripts, assets, scenes, and `ProjectSettings/` before introducing new systems.
2. **No destructive deletions:** Do not delete existing working files, template assets (`Assets/Audio`, `Assets/Materials`, `Assets/Prefabs`, `Assets/Scenes/GetStarted_Scene.unity`, `Assets/SourceFiles`, `Assets/Tutorials`, etc.), or rewrite Git history without explicit user approval.
3. **Preserve Unity GUIDs and `.meta` files:** Never delete, regenerate, or overwrite existing `.meta` files. When creating new scripts/assets referenced externally, ensure deterministic valid `.meta` files exist.
4. **No duplicate managers or services:** Reuse or extend `AppBootstrapper` and `AppServices` rather than creating competing bootstrapper singletons, duplicate cameras, duplicate `AudioListener`s, or duplicate `EventSystem`s.
5. **Respect phase boundaries:** Implement only the scope of the currently authorized phase. Do not prematurely implement future phases or leave misleading placeholder logic marked as complete.
6. **Honest verification:** Never claim a Unity Editor test, Play Mode check, or Android build passed unless it was actually executed. Mark unrun checks explicitly as `NOT VERIFIED` or `BLOCKED`.

## 4. Folder & Asset Conventions

- All game-owned code, scenes, prefabs, ScriptableObjects, art, audio, and tests live strictly under `Assets/_Game/`.
- Follow the exact hierarchy documented in `Documentation/FOLDER_STRUCTURE.md`.
- Keep all project documentation under `Documentation/`, plus root `README.md` and `AGENTS.md`.
- Never download, rip, or include copyrighted artwork, audio, or branding from Hill Climb Racing or other commercial games.
- Reference sprite import standard: `100` Pixels Per Unit (PPU), crisp cartoon filtering, mobile-compatible compression (ASTC for Android/iOS).

## 5. Architecture & Coding Standards

- **Assemblies:**
  - Runtime code: `Assets/_Game/Scripts/HillRacing.Runtime.asmdef`
  - Editor tools: `Assets/_Game/Editor/HillRacing.Editor.asmdef`
  - EditMode tests: `Assets/_Game/Tests/EditMode/HillRacing.Tests.EditMode.asmdef`
  - PlayMode tests: `Assets/_Game/Tests/PlayMode/HillRacing.Tests.PlayMode.asmdef`
- **Namespaces:** Match folder domain under `HillRacing.*`:
  - `HillRacing.Core`, `HillRacing.Configuration`, `HillRacing.Events`, `HillRacing.Input`, `HillRacing.Vehicles`, `HillRacing.Physics`, `HillRacing.Camera`, `HillRacing.Terrain`, `HillRacing.Environment`, `HillRacing.Collectibles`, `HillRacing.Gameplay`, `HillRacing.Economy`, `HillRacing.Upgrades`, `HillRacing.UI`, `HillRacing.Audio`, `HillRacing.SaveSystem`, `HillRacing.Utilities`, `HillRacing.Editor`.
- **Design Rules:**
  - Prefer plain C# services behind interfaces (`IGameStateService`, `ISceneLoader`, etc.) for pure logic so business rules are unit-testable in EditMode without MonoBehaviour coupling.
  - Use `ScriptableObject` assets for tunable configuration (`Assets/_Game/ScriptableObjects/`). Avoid hardcoded magic numbers.
  - Avoid circular dependencies; keep dependency arrows pointing inward toward `Configuration` and `Core` abstractions.
  - Validate serialized references explicitly with actionable error logs (`GameLogger.Error`).
  - Avoid unnecessary `Update()` loops, per-frame allocations, and runtime `FindObjectOfType` / `GameObject.Find` scene-wide searches.
  - Do not use deprecated Unity APIs (e.g., in Unity `6000.6.12f1` use `FindObjectsByType<T>()` without `FindObjectsSortMode`; prefer explicit serialized references over scene-wide searches; use `linearVelocity` over `velocity` on `Rigidbody2D`).
  - Do not create empty placeholder manager scripts solely to populate folders.

## 6. Dependency Management Rules

- Check `Packages/manifest.json` and `Packages/packages-lock.json` before adding any package.
- Prefer built-in or stable verified Unity packages compatible with `6000.6.12f1`. Do not add preview/experimental packages unnecessarily.
- Install dependencies only in the phase that actually requires them (e.g., `com.unity.2d.animation` in Phase 7 if skeletal driver animation is selected; Phase 4 chose custom procedural mesh + `EdgeCollider2D` without `com.unity.2d.spriteshape`; Phase 5 chose custom lightweight orthographic camera without `Unity.Cinemachine` coupling).
- Update `Documentation/DEPENDENCIES.md` whenever any package or SDK changes.

## 7. Testing & Validation Requirements

- Every new runtime system must include focused **EditMode** unit tests for pure logic and **PlayMode** smoke tests where Unity lifecycle or physics behavior is involved.
- Verify zero compilation errors and zero warnings across all 4 assemblies (`HillRacing.Runtime`, `HillRacing.Editor`, `HillRacing.Tests.EditMode`, `HillRacing.Tests.PlayMode`).
- Verify `Tools/Hill Racing/Validate Phase 1 Foundation` through `Validate Phase 5 Camera & Environment` AND `Tools/Hill Racing/Validate Full Game (Phases 1-15)` pass with zero errors.
- Use `Tools/Hill Racing/Build/*` (`Assets/_Game/Editor/BuildAutomation.cs`) for standardized Windows Development, Android Development APK, and Android Release AAB builds; never commit private `.keystore` files or credentials.

## 8. Documentation & Phase Completion Requirements

Before closing any phase:
1. Update `Documentation/TASKS.md` with accurate phase and task statuses.
2. Update `Documentation/CHANGELOG.md` with all created/modified files and behavior changes.
3. Update relevant system documentation (`ARCHITECTURE.md`, `DEPENDENCIES.md`, `PROJECT_SETTINGS.md`, `TESTING.md`, etc.) to distinguish **Implemented** vs **Planned**.
4. Generate a dedicated `Documentation/PHASE_XX_REPORT.md` using standardized statuses (`PASS`, `FAIL`, `NOT VERIFIED`, `BLOCKED`, `NOT APPLICABLE`).
5. Stop at the end of the phase and wait for explicit user approval before starting the next phase.
