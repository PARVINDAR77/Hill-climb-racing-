# Camera Architecture — Hill Climb Race

**Phase:** Phase 5 — Advanced Camera System, Multilayer Parallax Background & Environment Design  
**Engine:** Unity `6000.6.12f1` (URP `17.6.0`, Orthographic 2D Camera)  
**Status:** Implemented (Roslyn compilation `PASS`, static YAML/GUID integrity verified; Unity Editor Play Mode verification & live tuning `NOT VERIFIED`)

---

## 1. Selected Camera Architecture

- **Selected Option:** **Option A — Custom Lightweight Orthographic Camera Controller (`GameplayCameraController` + modular pure C# logic components)**
- **Evaluated Alternative:** Option B — Unity Cinemachine (`com.unity.cinemachine` `6.6.0`, installed from template but unused by any `HillRacing.*` script or `.asmdef`).

### Reasons for Selection
1. **Zero 1-Frame Parallax Lag:** `GameplayCameraController.LateUpdate()` computes the exact final camera world position and orthographic size first, then immediately invokes `CameraUpdated(pos, orthoSize, aspect, isTeleportReset)` in the exact same `LateUpdate` frame. `EnvironmentController` updates sky, clouds, repeating parallax tiles, and vegetation in lockstep — avoiding CinemachineBrain execution-order conflicts.
2. **EditMode-Testable Pure C# Math:** `CameraLookAhead`, `CameraZoomController`, `TerrainAwareCamera`, and `ApplySoftDeadZone` contain zero `MonoBehaviour` coupling and are directly unit-tested in EditMode across multiple speeds, airborne states, and aspect ratios.
3. **Zero Extra Assembly Dependencies:** Keeps `HillRacing.Runtime.asmdef` free of `Unity.Cinemachine` overhead and preserves mobile CPU budgets.
4. **No Competing Systems:** Temporary `DevelopmentFollowCamera` is removed from `Gameplay.unity` (retained solely on Phase 3's standalone `VehiclePhysicsTest.unity` sandbox).

### Trade-offs & Limitations
- Does not expose Cinemachine Studio Timeline blending or multi-virtual-camera cut scenes (not needed for 2D side-scrolling hill racing; optional cinematic transitions can be layered cleanly on `GameplayCameraController` if ever required).

---

## 2. Component Responsibilities & Update Timing

| Script | Namespace | Execution Timing | Responsibility |
|---|---|---|---|
| `CameraConfig` | `HillRacing.Configuration` | Asset (ScriptableObject) | Stores all framing, dead-zone, damping, look-ahead, zoom, airborne, landing, and terrain-aware parameters with `Validate(out string)`. |
| `CameraTargetProvider` | `HillRacing.Camera` | Event-driven / queried in `LateUpdate` | Supplies active vehicle's stable `CameraTarget` (chassis anchor, not wheels/driver head), `Rigidbody2D` velocity, and `VehicleGroundState`; handles respawns & null targets safely. |
| `CameraLookAhead` | `HillRacing.Camera` | Called in `LateUpdate` | Computes velocity-driven forward/stationary/reverse look-ahead with hysteresis and viewport-relative horizontal/vertical framing. |
| `CameraZoomController` | `HillRacing.Camera` | Called in `LateUpdate` | Filters speed, separates genuine jumps from suspension hops via airborne threshold + grace period, smoothly clamps orthographic zoom `[4.5, 7.5]`. |
| `TerrainAwareCamera` | `HillRacing.Camera` | Called in `LateUpdate` | Queries Phase 4 `ITerrainQueryService` (`allowUnloadedFallback: true`) ahead of the vehicle without generating chunks, improving uphill/valley/landing framing. |
| `GameplayCameraController` | `HillRacing.Camera` | `LateUpdate()` (post-physics interpolation) | Orchestrates dead-zone anchor, damping, zero-rotation lock (`z = -10`), reset snap, viewport telemetry, and emits `CameraUpdated` for lockstep parallax. |

---

## 3. Target & Reset Integration

- **Camera Target:** Uses Phase 3's `VehicleController.CameraTarget` (`Vehicle_Jeep/Chassis/CameraTarget` at local `(0, 0.35, 0)`), never parenting `Main Camera` to the rotating chassis and never tracking spinning wheels or driver head inertia.
- **Respawn / Restart (`SnapToTargetAndReset`):** Immediately clears damping velocities, resets look-ahead and zoom to baseline, teleports directly to the new spawn framing, and emits `CameraUpdated(..., isTeleportReset: true)` so `EnvironmentController` repositions all parallax layers cleanly in one frame.
