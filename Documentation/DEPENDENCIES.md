# Dependencies — Hill Climb Race

**Unity Version:** `6000.6.12f1 (ab2f669eaf9f)`  
**Last Verified:** 2026-12-04 (Phase 5)  
**Package Manifest Consistency:** `Packages/manifest.json` and `Packages/packages-lock.json` required **zero new packages** across Phases 2, 3, 4, and 5 (`UnityEngine.UI`, `Unity.TextMeshPro`, `com.unity.inputsystem`, `com.unity.modules.physics2d`, `com.unity.render-pipelines.universal`, and `com.unity.test-framework` were already installed) and remain 100% consistent.

> **Phase 4 Dependency Decision:** Selected **Option A (Custom Procedural Mesh + `EdgeCollider2D`)**, avoiding any dependency on `com.unity.2d.spriteshape`, third-party terrain generators, Addressables, Jobs, or Burst. Terrain materials use built-in `Universal Render Pipeline/Unlit` from pre-installed URP `17.6.0`.
> **Phase 5 Dependency Decision:** Selected **Option A (Custom Lightweight Orthographic Camera Controller)** over `com.unity.cinemachine`, guaranteeing zero 1-frame camera-to-parallax lag (`GameplayCameraController.CameraUpdated` drives `EnvironmentController` synchronously inside `LateUpdate`) and keeping `HillRacing.*` asmdefs free of `Unity.Cinemachine` coupling. Pre-installed `com.unity.cinemachine` `6.6.0` remains untouched in `manifest.json` for template compatibility.

---

## 1. Required & Planned Dependency Matrix

| Dependency | Identifier / Type | Installed Version | Required / Optional | Installation Status | Purpose | Compatibility (`6000.6.12f1`) | Official Documentation | Unresolved Issues |
|---|---|---|---|---|---|---|---|---|
| **2D Sprite** | `com.unity.2d.sprite` (Built-in UPM package) | Not in manifest (`1.0.0` available locally in `BuiltInPackages`) | Required (Phase 2/3 art & slicing) | **NOT INSTALLED in manifest** (deferred from Phase 1) | Sprite Editor window (slicing, pivots, borders, 2D physics shapes); `SpriteRenderer` itself is core engine | Compatible (`1.0.0` bundled with `6000.6.12f1`) | https://docs.unity3d.com/Packages/com.unity.2d.sprite@latest | Add via Package Manager (`1.0.0`) before sprite slicing in Phase 2/3 |
| **2D Sprite Shape** | `com.unity.2d.spriteshape` (Registry UPM package) | Not installed | Not Required (Phase 4 selected Custom Procedural Mesh) | **NOT INSTALLED (NOT NEEDED)** | Evaluated in Phase 4 and bypassed in favor of custom procedural mesh + `EdgeCollider2D` | N/A | https://docs.unity3d.com/Packages/com.unity.2d.spriteshape@latest | None — zero SpriteShape dependency |
| **2D Animation** | `com.unity.2d.animation` (Registry UPM package) | Not installed | Required (Phase 7 Driver) | **PLANNED (Phase 7)** | Skeletal 2D rigging and driver animation | Verify stable version via UPM for `6000.6.12f1` in Phase 7 | https://docs.unity3d.com/Packages/com.unity.2d.animation@latest | Deferred to Phase 7 per dependency rules |
| **Cinemachine** | `com.unity.cinemachine` (Built-in UPM package) | `6.6.0` | Optional (Bypassed in Phase 5) | **INSTALLED (NOT REFERENCED BY `HillRacing.*`)** (`manifest.json` depth 0) | Preserved from project template; Phase 5 implemented Option A (`GameplayCameraController`) directly on Unity `Camera` for zero-lag synchronous parallax updates | Verified compatible (`6.6.0` builtin) | https://docs.unity3d.com/Packages/com.unity.cinemachine@latest | None |
| **Input System** | `com.unity.inputsystem` (Registry UPM package) | `1.20.1` | Required (Phase 3 Controls) | **INSTALLED & ACTIVE** (`manifest.json` depth 0; `activeInputHandler: 1`; referenced by all 4 `HillRacing.*` asmdefs) | Unified touch (`InputSystemUIInputModule`), keyboard (`InputAction`), and future gamepad input abstraction | Verified compatible (`1.20.1`) | https://docs.unity3d.com/Packages/com.unity.inputsystem@latest | None |
| **Unity UI** | `com.unity.ugui` (Built-in UPM package) | `2.6.0` | Required (Phase 2/8/9 UI) | **INSTALLED** (`manifest.json` depth 0) | Responsive Canvas menus, pedals, and gameplay HUD | Verified compatible (`2.6.0` builtin) | https://docs.unity3d.com/Packages/com.unity.ugui@latest | None |
| **TextMeshPro** | Bundled in `com.unity.ugui` (`Unity.TextMeshPro.dll`) | `2.6.0` (bundled) | Required (Phase 2/8/9 UI) | **INSTALLED** (`Assets/TextMesh Pro/` resources present) | Crisp SDF UI text rendering across mobile resolutions | Verified compatible (merged into uGUI in Unity 6) | https://docs.unity3d.com/Packages/com.unity.ugui@latest | None |
| **Test Framework** | `com.unity.test-framework` (Built-in UPM package) | `1.8.0` (with `com.unity.ext.nunit` `2.1.0`) | Required (Phase 1+ QA) | **INSTALLED** (`packages-lock.json` depth 1, compiled in `Library/ScriptAssemblies`) | EditMode unit tests and PlayMode integration/smoke tests | Verified compatible (`1.8.0` builtin) | https://docs.unity3d.com/Packages/com.unity.test-framework@latest | Optionally pin explicitly at depth 0 in `manifest.json` via Unity Package Manager |
| **2D Physics** | `com.unity.modules.physics2d` & `com.unity.modules.physicscore2d` (Built-in Engine Modules) | `1.0.0` | Required (Phase 1+ Physics) | **INSTALLED** (`manifest.json` depth 0) | `Rigidbody2D`, `WheelJoint2D`, `Collider2D`, collision layers and matrix | Verified compatible (`1.0.0` builtin) | https://docs.unity3d.com/Manual/Physics2DReference.html | None |
| **Android Build Support** | Unity Hub Platform Module (`AndroidPlayer`) | Not installed | Required (Primary platform) | **MISSING (BLOCKED)** | Compiling and packaging Android APK / AAB builds | Must match `6000.6.12f1` in Unity Hub | https://docs.unity3d.com/Manual/android-sdksetup.html | Install **Android Build Support** via Unity Hub → Installs → `6000.6.12f1` → Add Modules |
| **Android SDK & NDK** | External SDK/NDK (bundled via Unity Hub) | Not installed | Required (Primary platform) | **MISSING (BLOCKED)** | Android API compilation and IL2CPP ARM64 native compilation | Must match Unity Hub recommended versions for `6000.6.12f1` | https://docs.unity3d.com/Manual/android-sdksetup.html | Install via Unity Hub Android Build Support sub-module |
| **OpenJDK** | External JDK (bundled via Unity Hub) | Not installed | Required (Primary platform) | **MISSING (BLOCKED)** | Gradle / Android build toolchain | Must match Unity Hub recommended JDK for `6000.6.12f1` | https://docs.unity3d.com/Manual/android-sdksetup.html | Install via Unity Hub Android Build Support sub-module |

---

## 2. Other Pre-Installed Project Packages (Preserved)

| Package | Identifier | Installed Version | Purpose | Notes |
|---|---|---|---|---|
| Universal RP | `com.unity.render-pipelines.universal` | `17.6.0` | Active render pipeline | Preserved from project template |
| Splines | `com.unity.splines` | `2.9.2` | Transitive dependency of Cinemachine | Preserved |
| Burst / Collections / Mathematics | `com.unity.burst` `2.0.0`, `com.unity.collections` `6.6.0`, `com.unity.mathematics` `1.4.0` | Built-in transitive | URP/engine performance dependencies | Preserved |
| IDE Integrations | `com.unity.ide.visualstudio` `2.0.27`, `com.unity.ide.rider` `3.1.0` | Registry | C# IDE project generation | Preserved |
| Collab Proxy / IET Framework | `com.unity.collab-proxy` `2.15.0`, `com.unity.learn.iet-framework` `6.0.8` | Registry | Pre-existing template packages | Preserved untouched in Phase 1 |

---

## 3. Dependency Rules for Future Phases

- **Phase 2 / Phase 3:** Add `com.unity.2d.sprite` (`1.0.0`, builtin) via Unity Package Manager when sprite asset slicing/pivots begin, and pin `com.unity.test-framework` (`1.8.0`) directly if desired.
- **Phase 4 (Completed):** Custom procedural mesh + `EdgeCollider2D` selected; zero new packages added.
- **Phase 5 (Completed):** Custom lightweight orthographic camera + multilayer parallax/environment controllers selected; zero new packages added.
- **Phase 7:** Install stable `com.unity.2d.animation` compatible with `6000.6.12f1` if skeletal 2D rigging is used for the driver.
- **Before Phase 15 (Mobile Testing):** Android Build Support, Android SDK, Android NDK, and OpenJDK must be installed via Unity Hub.
- Never install preview/experimental packages or third-party SDKs (analytics, ads, IAP) during offline-first foundation phases.
