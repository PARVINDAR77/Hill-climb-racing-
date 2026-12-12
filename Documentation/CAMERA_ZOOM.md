# Dynamic Camera Zoom, Airborne & Landing Behaviour — Hill Climb Race

**Primary Script:** `CameraZoomController.cs`  
**Default Config:** `Assets/_Game/ScriptableObjects/Cameras/Camera_Countryside_Default.asset`

---

## 1. Initial Zoom & Airborne Settings

| Parameter | Initial Baseline | Final Tuned | Rationale |
|---|---:|---|---|
| `defaultOrthographicSize` | `5.5` | *Pending live Play Mode pass* | Crisp vehicle readability with strong upcoming hill visibility |
| `minOrthographicSize` | `4.5` | *Pending live Play Mode pass* | Lower zoom safety floor |
| `maxOrthographicSize` | `7.5` | *Pending live Play Mode pass* | Upper cap preserving vehicle legibility on mobile screens |
| `maxSpeedZoomAddition` | `+1.0` (over `speedZoomCurve`, ref `14 u/s`) | *Pending live Play Mode pass* | Gives extra reaction time at high speed |
| `maxAirborneZoomAddition` | `+1.0` | *Pending live Play Mode pass* | Reveals landing zone during big hill jumps |
| `terrainAwareZoomWeight` | `+0.45` | *Pending live Play Mode pass* | Mild zoom-out ahead of steep crests / deep valleys |
| `zoomDampingTime` | `0.50 s` | *Pending live Play Mode pass* | Silky zoom transitions with zero sudden snaps |
| `speedFilterRate` | `4.5` | *Pending live Play Mode pass* | Exponential low-pass filter removing wheel-bump velocity noise |
| `airborneTrackingThreshold` | `0.22 s` | *Pending live Play Mode pass* | Ignores brief suspension contact hops over small bumps |
| `groundedGracePeriod` | `0.12 s` | *Pending live Play Mode pass* | Prevents airborne/grounded oscillation on bumpy landings |
| `landingRecoveryDuration` | `0.45 s` | *Pending live Play Mode pass* | Gradual return toward default zoom after touchdown |
| `enableCameraShake` | `false` | *Disabled by default* | Preserves mobile gameplay readability |

---

## 2. Zoom Stability Safeguards

1. **Filtered Chassis Speed Only:** Uses exponentially filtered `chassisRigidbody.linearVelocity.magnitude`, never noisy wheel angular speed.
2. **Airborne Hysteresis:** Requires continuous `VehicleGroundState.IsAirborne` for `>= 0.22s` before engaging airborne zoom (`isSustainedAirborne = true`), and `>= 0.12s` of ground contact before beginning smooth landing recovery (`MoveTowards` over `landingRecoveryDuration`).
3. **Hard Bounds:** Final orthographic size is strictly clamped to `[MinOrthographicSize, MaxOrthographicSize]` before and after `SmoothDamp`.
4. **Terrain Streaming Safety:** `TerrainStreamingController` reads `GameplayCameraController.MaxConfiguredOrthographicSize (7.5)` + `MaxConfiguredLookAhead (5.0)` so zooming out to `7.5` on `21:9` displays never exposes unloaded terrain chunks or soil mesh bottom edges (`groundDepth = 20 > 2 × 7.5`).
