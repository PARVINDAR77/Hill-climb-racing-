# Implementation Plan — 16-Phase Roadmap

**Current Active Phase:** Phase 1 — Project Foundation & Technical Architecture  
**Rule:** Do not advance to the next phase without explicit user approval.

---

| Phase | Name | Primary Deliverables | Status |
|---|---|---|---|
| **Phase 1** | **Project Foundation** | Project audit, Unity settings, layers/sorting/collision matrix, `Assets/_Game/` hierarchy, minimal `GameConfig` + `AppBootstrapper` + `AppServices` + `GameStateManager` + `SceneLoaderService`, foundational scenes (`Bootstrap`, `MainMenu`, `Gameplay`), smoke tests, `.gitignore`, full documentation | **In Progress / Completing** |
| **Phase 2** | **Splash and Loading Screen** | Original splash/branding scene or overlay, async scene loading coordinator with progress bar, smooth transition from `Bootstrap` to `MainMenu` | Planned |
| **Phase 3** | **Vehicle Physics and Controls** | `InputService` (Unity Input System touch + keyboard), `VehicleConfig` ScriptableObject, 2D chassis + independent `WheelJoint2D` wheels, suspension tuning, gas/brake & air pitch torque | Planned |
| **Phase 4** | **Terrain Generation** | Deterministic/seeded endless procedural terrain chunk generator, smooth hills + escalating difficulty curve, `EdgeCollider2D` + visual mesh/SpriteShape rendering, chunk pooling | Planned |
| **Phase 5** | **Camera and Parallax Background** | Cinemachine 2D tracking camera, speed-based look-ahead & orthographic zoom, multilayer parallax controller (`Sky`, `Clouds`, `FarBackground`, `NearBackground`, `Foreground`) | Planned |
| **Phase 6** | **Fuel, Coins and Distance** | Procedural coin & fuel can placement along terrain, trigger collection, fuel drain & low-fuel warning, distance & best-distance tracker | Planned |
| **Phase 7** | **Driver Animation, Stunts and Crash Detection** | Articulated driver torso/head physics joints, head-to-ground/hazard crash detection, air-time & flip stunt detector with rewards | Planned |
| **Phase 8** | **Gameplay HUD and Game Over** | Responsive safe-area HUD (pedals, fuel gauge, coins, distance, RPM, pause), stunt toasts, Game Over summary modal with Retry / Garage flow | Planned |
| **Phase 9** | **Main Menu and Vehicle Selection** | Main menu layout, vehicle carousel/garage preview, locked/unlocked state display, active vehicle selection | Planned |
| **Phase 10** | **Stage Selection** | Stage selector UI, biome preview cards, per-stage best distance records, stage unlock progression | Planned |
| **Phase 11** | **Upgrades and Economy** | `EconomyService`, `UpgradeConfig` curves (Engine, Suspension, Tires, Fuel/4WD), upgrade purchase UI, live stat preview, vehicle paint/customization | Planned |
| **Phase 12** | **Save System and Progression** | Offline local JSON save/load service, schema versioning, atomic write + backup recovery, settings persistence | Planned |
| **Phase 13** | **Additional Vehicles and Environments** | Additional original vehicles and biome stages with distinct physics modifiers (gravity, surface friction, hill amplitude) | Planned |
| **Phase 14** | **Audio, Animation and Visual Effects** | AudioMixer bus routing (Master/Music/SFX/Engine/UI), dynamic RPM engine loop, dirt/dust/exhaust/coin/crash particles, UI micro-animations | Planned |
| **Phase 15** | **Optimization and Mobile Testing** | Android Build Support verification, profiling (CPU/GPU/GC/Physics2D), sprite atlasing, draw-call reduction, aspect-ratio & touch ergonomics testing on devices | Planned |
| **Phase 16** | **Final Build and Release** | Final branding/package IDs, release keystore signing (out-of-repo), AAB/APK & iOS build verification, final QA sign-off | Planned |
