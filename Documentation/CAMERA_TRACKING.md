# Camera Tracking, Look-Ahead & Terrain-Aware Framing — Hill Climb Race

**Primary Scripts:** `GameplayCameraController.cs`, `CameraLookAhead.cs`, `TerrainAwareCamera.cs`  
**Default Config:** `Assets/_Game/ScriptableObjects/Cameras/Camera_Countryside_Default.asset`

---

## 1. Viewport-Relative Vehicle Composition

Instead of relying solely on fixed world offsets that break across `4:3`, `16:9`, and `21:9` displays, `CameraLookAhead.ComputeTotalHorizontalOffset` calculates camera framing directly from the live orthographic viewport width `viewWidth = 2 * orthoSize * aspect`:

- **Forward Driving (`forwardViewportX = 0.32`):** Places the vehicle at ~32% from the left edge so ~68% of the screen previews upcoming hills, crests, and landing valleys.
- **Stationary (`stationaryViewportX = 0.38`):** Settles calmly slightly left of center.
- **Reverse Driving (`reverseViewportX = 0.62`):** Smoothly transitions framing toward the right side (`reverseLookAheadFactor = 0.70`) so reverse terrain stays visible.
- **Vertical Composition (`vehicleViewportY = 0.45`):** Keeps the complete vehicle, both wheels, driver, and terrain clear of the bottom corner Gas/Brake pedals.
- **Hard Safety Clamp:** Total horizontal offset is clamped to `±32%` of live viewport width so the vehicle can never leave `[18% .. 82%]` horizontally on any aspect ratio.

---

## 2. Smooth Follow, Dead Zone & Direction Hysteresis

- **Soft Dead Zone (`deadZoneWidth = 0.70`, `deadZoneHeight = 0.55`):** `ApplySoftDeadZone` suppresses minor idle suspension bobbing without shaking the camera, then smoothly pulls the follow anchor once the vehicle exits the dead zone.
- **Independent Damping:** Horizontal damping (`0.25s`) stays responsive to acceleration while vertical damping (`0.35s`) absorbs rapid bump ripples without excessive lag.
- **Direction Hysteresis (`directionChangeThreshold = 0.85 u/s`):** Prevents look-ahead direction flicker when creeping, rolling back slightly on a steep hill, or settling at idle.
- **Zero Rotation:** `transform.SetPositionAndRotation(finalPos, Quaternion.identity)` guarantees the camera never tilts with chassis pitch or flips.

---

## 3. Terrain-Aware Vertical Framing (`TerrainAwareCamera.cs`)

Each `LateUpdate()`, `TerrainAwareCamera.Evaluate(...)` queries `ITerrainQueryService` at `4` evenly spaced points across `14` world units ahead of the vehicle (`allowUnloadedFallback: true` — **never forces terrain chunk creation**):
- Computes average upcoming elevation relative to current ground height and applies a clamped vertical bias (`terrainVerticalInfluence = 0.28`, `maxVerticalTerrainBias = ±1.8` units) so upcoming hill crests and valleys enter view naturally.
- While sustained airborne (`heightAboveGround > 1.5`), applies a gentle downward bias (`1 - airborneVerticalInfluence`) so likely landing terrain remains visible beneath jumps rather than panning into empty sky.
- Safely returns `TerrainFramingHint.None` (`bias = 0`) if no terrain query service is available.
