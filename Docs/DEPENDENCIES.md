# Dependencies — Hill Climb Race

**Last Updated:** 2026-12-05

---

## 1. System Purpose
Track the pinned Unity Editor version, verified Unity packages in `Packages/manifest.json`, internal `.asmdef` assembly dependencies, and third-party dependency policy.

## 2. Unity Version & Render/Input Stack
- **Unity Editor:** `6000.6.12f1 (ab2f669eaf9f)` (pinned; do not upgrade/downgrade without explicit user approval).
- **Render Pipeline:** `com.unity.render-pipelines.universal` `17.6.0` (URP).
- **Input Handler:** `com.unity.inputsystem` `1.20.1` (`activeInputHandler: 1`).
- **UI & Text:** `com.unity.ugui` `2.6.0` (includes TextMeshPro in Unity 6).

## 3. Verified Package Inventory (`Packages/manifest.json`)

| Package | Version | Role in Project |
|---|---|---|
| `com.unity.render-pipelines.universal` | `17.6.0` | Active URP render pipeline & 2D materials |
| `com.unity.inputsystem` | `1.20.1` | Keyboard + UI Input Module + mobile touch integration |
| `com.unity.ugui` | `2.6.0` | Responsive Canvas UI & TextMeshPro |
| `com.unity.cinemachine` | `6.6.0` | Present from Unity template (gameplay intentionally uses lightweight custom `GameplayCameraController` for zero-alloc terrain clamping) |
| `com.unity.modules.physics2d` / `physicscore2d` | `1.0.0` | `Rigidbody2D`, `WheelJoint2D`, `EdgeCollider2D`, `CircleCollider2D`, `PolygonCollider2D`, `PhysicsMaterial2D` |
| `com.unity.modules.audio` | `1.0.0` | Pooled SFX, looping music, dynamic pitch engine audio |
| `com.unity.modules.jsonserialize` | `1.0.0` | Local atomic JSON persistence |
| `com.unity.modules.androidjni` | `1.0.0` | Android IL2CPP ARM64 target |
| `com.unity.ide.visualstudio` / `rider` | `2.0.27` / `3.1.0` | IDE project generation |

*Zero third-party Asset Store SDKs, ad SDKs, or copyrighted commercial assets are installed.*

## 4. Internal Assembly Definitions (`.asmdef`)
1. `Assets/_Game/Scripts/HillRacing.Runtime.asmdef` → references `Unity.InputSystem`, `Unity.TextMeshPro`, `Unity.RenderPipelines.Universal.Runtime`.
2. `Assets/_Game/Editor/HillRacing.Editor.asmdef` → references `HillRacing.Runtime`, `Unity.InputSystem`, `Unity.TextMeshPro` (`Editor` only).
3. `Assets/_Game/Tests/EditMode/HillRacing.Tests.EditMode.asmdef` → references `HillRacing.Runtime`, `HillRacing.Editor`, `UnityEngine.TestRunner`, `UnityEditor.TestRunner`, `nunit.framework.dll` (`Editor` only).
4. `Assets/_Game/Tests/PlayMode/HillRacing.Tests.PlayMode.asmdef` → references `HillRacing.Runtime`, `Unity.InputSystem`, `Unity.TextMeshPro`, `UnityEngine.TestRunner`, `nunit.framework.dll`.

## 5. Scene Setup, Inspector Configuration & Integration
- All game scripts compile strictly within the 4 `.asmdef` assemblies with zero circular references and zero deprecated Unity 6000.6 APIs.
- Adding a package requires checking `Packages/manifest.json` and updating both `Docs/DEPENDENCIES.md` and `Documentation/DEPENDENCIES.md`.

## 6. Testing Instructions & Known Limitations
- Verify compilation across all 5 targets (`Runtime`, `Editor`, `EditMode`, `PlayMode.Editor`, `PlayMode.Player`) with `/warn:4 /warnaserror`.
- Do not add preview/experimental packages unless required by an approved phase.
