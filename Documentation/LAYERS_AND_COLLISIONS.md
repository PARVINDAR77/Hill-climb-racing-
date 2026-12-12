# Layers, Sorting Layers, and 2D Collision Matrix

**Configured In:** `ProjectSettings/TagManager.asset` and `ProjectSettings/Physics2DSettings.asset`

---

## 1. Physics Layers (`TagManager.asset`)

Built-in layers (`0–5`) and pre-existing template tags (`CinemachineTarget`, `Hidden_Area_1..3`, `Cube_Spawn_Point_1..2`) were preserved untouched.

| Layer Index | Layer Name | Owner / Purpose | Collider Mode |
|---|---|---|---|
| `0` | `Default` | Unity built-in default (template & prototyping) | Standard |
| `1` | `TransparentFX` | Unity built-in | Non-gameplay |
| `2` | `Ignore Raycast` | Unity built-in | Non-gameplay |
| `3` | *(reserved)* | Unity built-in unused slot | — |
| `4` | `Water` | Unity built-in | Non-gameplay |
| `5` | `UI` | Unity UI Canvas elements | Non-physics |
| **`6`** | **`Ground`** | Procedural terrain surface (`EdgeCollider2D` / `PolygonCollider2D`) and solid ground props | Solid (`Static` Rigidbody2D or static Collider2D) |
| **`7`** | **`VehicleBody`** | Vehicle chassis & suspension frame colliders | Solid (`Dynamic` Rigidbody2D) |
| **`8`** | **`VehicleWheel`** | Independent front/rear wheel `CircleCollider2D`s | Solid (`Dynamic` Rigidbody2D via `WheelJoint2D`) |
| **`9`** | **`Driver`** | Driver torso and head colliders (head impact triggers crash detection in Phase 7) | Solid/Sensor (`Dynamic` Rigidbody2D linked via joints) |
| **`10`** | **`Collectible`** | Coins and fuel cans placed along terrain | Trigger (`isTrigger = true`) |
| **`11`** | **`Hazard`** | Environmental obstacles, spikes, mud/water traps, fall kill zones | Solid or Trigger depending on hazard type |
| **`12`** | **`Trigger`** | Distance checkpoints, bridge triggers, stunt zones, stage markers | Trigger (`isTrigger = true`) |

> **Background Elements:** Sky, clouds, mountains, distant hills, and decorative foreground sprites do **not** have `Collider2D` components and remain on `Default` (or purely visual objects), incurring zero 2D physics cost.

---

## 2. Sorting Layers (`TagManager.asset` — Background to Foreground)

Unity's required `Default` (`uniqueID: 0`) layer is retained first, followed by the 12 ordered gameplay sorting layers:

| Order | Sorting Layer Name | `uniqueID` | Visual Content |
|---|---|---|---|
| 0 | `Default` | `0` | Built-in Unity fallback |
| 1 | `Sky` | `100001` | Sky gradient, sun/moon, stars |
| 2 | `Clouds` | `100002` | Slow parallax cloud bands |
| 3 | `FarBackground` | `100003` | Distant mountains, skyline silhouettes |
| 4 | `NearBackground` | `100004` | Rolling mid-distance hills, distant trees |
| 5 | `Environment` | `100005` | Stage props behind the track (trees, signs, rocks, poles) |
| 6 | `Terrain` | `100006` | Drivable ground fill and top grass/snow/sand cap |
| 7 | `Collectibles` | `100007` | Coins, fuel cans, bonus pickups |
| 8 | `Vehicle` | `100008` | Suspension arms, chassis body, tires/hubs |
| 9 | `Driver` | `100009` | Driver body, arms, head/helmet |
| 10 | `Effects` | `100010` | Dirt/dust kicks, exhaust smoke, coin sparkles, crash bursts |
| 11 | `Foreground` | `100011` | Occasional parallax foreground silhouettes/tufts |
| 12 | `UI` | `100012` | World-space UI indicators and Screen-Space Camera overlays |

---

## 3. 2D Layer Collision Matrix (`Physics2DSettings.asset`)

Built-in layers `0–5` retain their mutual collisions so existing template scenes are unaffected. Game layers (`6–12`) are configured explicitly as follows (`X` = collides, `.` = ignored):

| Layer | `Default (0)` | `UI (5)` | `Ground (6)` | `VehicleBody (7)` | `VehicleWheel (8)` | `Driver (9)` | `Collectible (10)` | `Hazard (11)` | `Trigger (12)` |
|---|:---:|:---:|:---:|:---:|:---:|:---:|:---:|:---:|:---:|
| **`Default (0)`** | X | X | X | X | X | X | . | X | X |
| **`UI (5)`** | X | X | . | . | . | . | . | . | . |
| **`Ground (6)`** | X | . | . | **X** | **X** | **X** | . | . | . |
| **`VehicleBody (7)`** | X | . | **X** | . | . | . | **X** | **X** | **X** |
| **`VehicleWheel (8)`** | X | . | **X** | . | . | . | **X** | **X** | **X** |
| **`Driver (9)`** | X | . | **X** | . | . | . | **X** | **X** | **X** |
| **`Collectible (10)`** | . | . | . | **X** | **X** | **X** | . | . | . |
| **`Hazard (11)`** | X | . | . | **X** | **X** | **X** | . | . | . |
| **`Trigger (12)`** | X | . | . | **X** | **X** | **X** | . | . | . |

### Design Rationale & Documented Consequences
- **`VehicleBody`, `VehicleWheel`, and `Driver` do not collide with each other:** Prevents internal jitter, wheel-well snagging, and solver explosion when suspension compresses tightly or the driver bobs inside the cockpit.
- **`Driver` collides with `Ground` and `Hazard`:** Directly enables Phase 7 head-impact crash detection when the vehicle flips upside down.
- **`Collectible` collides only with `VehicleBody`, `VehicleWheel`, and `Driver`:** Ensures coins and fuel cans never trigger against terrain, hazards, triggers, or stray `Default` objects; all collectible colliders will be triggers (`isTrigger = true`) so they never impart physics impulses to the vehicle.
- **`Ground` does not collide with `Ground`, `Collectible`, `Hazard`, or `Trigger`:** Eliminates redundant broadphase pairs across procedural terrain chunks.
- **No global collision disable:** Built-in layers (`0–5`) and unused slots (`13–31`) remain enabled so future layers or existing template objects behave predictably until assigned.

---

## 4. Phase 3 Active Layer Assignments (Implemented)

| GameObject / Prefab | Physics Layer | Sorting Layer / Order | Purpose |
|---|---|---|---|
| `Vehicle_Jeep/Chassis` | `VehicleBody (7)` | Child `BodySprite`: `Vehicle` / `10`; Struts: `Vehicle` / `5` | Collides with `Ground (6)`; ignores `VehicleWheel (8)` & `Driver (9)` |
| `Vehicle_Jeep/FrontWheel`, `RearWheel` | `VehicleWheel (8)` | Child `WheelVisual`: `Vehicle` / `20` | Collides with `Ground (6)`; `WheelGroundSensor` filters to `Ground (6)` bitmask (`64`); ignores `VehicleBody (7)` & sibling wheel |
| `Vehicle_Jeep/Chassis/DriverVisualRoot/*` | *(No Collider in Phase 3)* | `Driver` / `1` (body), `2` (head) | Visual separation ready for Phase 7 `Driver (9)` colliders |
| `DevelopmentTestTrack` (`VehiclePhysicsTest.unity`) | `Ground (6)` | `Terrain` / `0` (dirt), `1` (grass) | Continuous temporary test track `EdgeCollider2D` with `PM_Ground_Default` |
| `TerrainChunk/GroundCollider` (`Gameplay.unity` & `TerrainGenerationTest.unity`) | `Ground (6)` | — | Static pooled chunk `EdgeCollider2D` (`PM_Ground_Default`, `useAdjacentStartPoint`/`EndPoint = true`, no `Rigidbody2D`) |
| `TerrainChunk/SoilMesh` & `GrassSurface` | `Default (0)` *(No Collider)* | `Terrain` / `0` (`SoilMesh`, `Z=0.2`), `1` (`GrassSurface`, `Z=0.1`) | Visual-only meshes cleanly behind `Vehicle` (`100008`, `Z=0`) |
