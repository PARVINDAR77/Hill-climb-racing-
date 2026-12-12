# Temporary Physics Test Track — Hill Climb Race

**Scene Path:** `Assets/_Game/Scenes/Development/VehiclePhysicsTest.unity`  
**Build Settings Status:** Intentionally **excluded** from `ProjectSettings/EditorBuildSettings.asset` (development sandbox only; production build remains `Bootstrap`, `MainMenu`, `Gameplay`).  
**Scope Note:** This is a **temporary Phase 3 test track**, NOT the Phase 4 procedural endless terrain system.

---

## 1. Scene Architecture (`VehiclePhysicsTest.unity`)

The scene contains 13 GameObjects with zero duplicate cameras, `AudioListener`s, or `EventSystem`s:

| GameObject | Key Components | Role |
|---|---|---|
| `Main Camera` | `Camera` (Orthographic, Size `6`), `UniversalAdditionalCameraData`, `AudioListener`, `DevelopmentFollowCamera` | Temporary smooth-damped 2D follow camera (`offset = (2.8, 1.2, -10)`, `smoothTime = 0.14s`), locked upright (never rotates with chassis). |
| `EventSystem` | `EventSystem`, `InputSystemUIInputModule` (default actions auto-assigned) | Handles UI touch pedals and Reset button via New Input System. |
| `VehicleControls` | Canvas (`1920×1080`, Match `0.5`), `SafeAreaController`, `TouchVehicleInput`, `BrakePedal`, `GasPedal`, `ResetButton`, `DebugTelemetryPanel` (`VehicleDebugOverlay`) | On-screen touch controls, reset button, and optional live physics telemetry overlay. |
| `InputRoot` | `KeyboardVehicleInput`, `VehicleInputRouter` | Combines keyboard (`D`/`Right`, `A`/`Left`, `R`) and touch inputs with `BrakePriority`. |
| `VehicleSpawnPoint` | `Transform` at `(0, 1.35, 0)` | Deterministic vehicle spawn & reset position above the flat starting runway. |
| `VehicleSystems` | `VehicleSpawner`, `VehicleResetController` | Spawns `Vehicle_Jeep.prefab` using `Vehicle_Jeep_Default.asset` on `Start()`, connects camera + telemetry overlay, handles `R` / UI reset and fall-out-of-bounds (`y < -20`) auto-reset. |
| `DevelopmentTestTrack` | `Rigidbody2D` (`Static`), `EdgeCollider2D` (`PM_Ground_Default`), `DevelopmentTestTrack` (Layer `Ground [6]`) | Generates a single continuous gap-free collider and simple dirt/grass visual meshes on `Awake()`. |

---

## 2. Test Track Section Profile (`DevelopmentTestTrack.cs`)

The track runs continuously from `x = -14` to `x = 285` sampled at `0.5`-unit intervals (~600 collider vertices) with left and right vertical safety backstop walls so the vehicle cannot drive off the world edges.

| # | X Range (World Units) | Track Feature | Approximate Grade / Geometry | Primary Physics Behaviors Tested |
|---|---|---|---|---|
| 0 | `x = -14` | Left safety backstop wall | Vertical wall (`y = 0..8`) | Prevents reversing off the start of the track |
| 1 | `-14 .. 12` | **Flat starting runway** | `0°` flat | Idle suspension settling, initial acceleration, braking, reverse, coasting |
| 2 | `12 .. 34` | **Small bumps** | Smooth sine-enveloped periodic undulations | High-frequency suspension compliance, wheel-ground contact stability, grace timer |
| 3 | `34 .. 54` | **Gentle uphill** | `~10°` (`tan 10° ≈ 0.176`) | Baseline climbing torque and weight transfer |
| 4 | `54 .. 76` | **Medium uphill** | `~20°` (`tan 20° ≈ 0.364`) | Sustained climb grip, rear tire traction, chassis pitch |
| 5 | `76 .. 96` | **Steep uphill** | `~30°` (`tan 30° ≈ 0.577`) | Peak torque curve evaluation, natural wheel slip, front-wheel lift tendency |
| 6 | `96 .. 126` | **Crest & downhill** | `~-18°` (`tan -18° ≈ -0.325`) | Gravity-driven coasting above `maxForwardSpeed`, progressive downhill braking |
| 7 | `126 .. 176` | **Rolling hills** | Smooth periodic hill wave (`amplitude 0.42` slope) | Rhythmic compression/extension, airtime crests, momentum carryover |
| 8 | `176 .. 190` | **Small jump ramp** | Smooth kick up to `~22°`, clean launch lip | Full airborne transition (`VehicleContactState.Airborne`), mid-air Gas/Brake pitch balancing |
| 9 | `190 .. 220` | **Smooth landing zone** | Gently sloped catch (`-0.18 → 0`) | Landing shock absorption, continuous collision integrity, anti-bounce damping |
| 10 | `220 .. 252` | **Flat stopping area** | `0°` flat | Post-jump braking, coasting deceleration, reverse testing |
| 11 | `252 .. 272` | **Stress-test slope** | `~40°` (`tan 40° ≈ 0.839`) | Intentional limit-testing slope to validate grip limits, stall/rollback, and overturn recovery |
| 12 | `272 .. 285` | Summit runout + right wall | Flat + vertical wall (`+10` height) | Safe track termination |

---

## 3. Physics & Rendering Details

- **Single Continuous `EdgeCollider2D`:** Eliminates internal polygon seams that cause phantom wheel snags ("ghost collisions") in 2D vehicle physics.
- **Layer & Material:** Assigned to `Ground (6)` with `Assets/_Game/PhysicsMaterials/PM_Ground_Default.physicsMaterial2D` (`friction = 0.9`, `bounciness = 0`).
- **Simple Visual Ribbon Meshes:** Built once in `Awake()` (`TrackDirtVisual` on `Terrain / Order 0`, `TrackGrassVisual` on `Terrain / Order 1`) using `Sprites/Default` (fallback `Universal Render Pipeline/Unlit`), incurring zero per-frame allocations.
- **Context Menu Support:** Right-click `DevelopmentTestTrack` in the Inspector and choose **Rebuild Test Track** to preview changes if `pointSpacing`, `fillDepth`, or colors are adjusted.
