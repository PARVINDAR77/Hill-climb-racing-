# Suspension System — Hill Climb Race

**Phase:** Phase 3 — Vehicle Physics, Suspension, Driving Controls & Playable Prototype  
**Engine Feature:** Unity 2D `WheelJoint2D` (`JointSuspension2D` + `JointMotor2D`)  
**Status:** Implemented (Roslyn compile & static integrity verified; Unity Editor Play Mode tuning pending)

---

## 1. Joint & Hierarchy Configuration

Each wheel is attached to the `Chassis` `Rigidbody2D` via a dedicated `WheelJoint2D` component mounted on the `Chassis` GameObject:

| Property | Front `WheelJoint2D` | Rear `WheelJoint2D` | Rationale |
|---|---|---|---|
| `connectedBody` | `FrontWheel` `Rigidbody2D` | `RearWheel` `Rigidbody2D` | Independent wheel rotation and vertical spring travel |
| `enableCollision` | `false` | `false` | Eliminates internal chassis-to-wheel solver jitter |
| `autoConfigureConnectedAnchor` | `false` | `false` | Deterministic wheel hub alignment across respawns |
| `anchor` (Chassis local) | `(0.95, -0.52)` | `(-0.95, -0.52)` | `1.90`-unit wheelbase aligned to `SPR_VEH_Jeep_Body` wheel wells |
| `connectedAnchor` (Wheel local) | `(0.0, 0.0)` | `(0.0, 0.0)` | Exact wheel rotation center |
| `suspension.frequency` | `4.0 Hz` | `4.0 Hz` | Responsive off-road spring compliance without rigid bouncing |
| `suspension.dampingRatio` | `0.70` | `0.70` | Near-critical damping to settle smoothly after bumps and jumps |
| `suspension.angle` | `90°` | `90°` | Vertical suspension travel axis relative to chassis |

> **Critical Prefab Rule:** `FrontWheel` and `RearWheel` are sibling children of `Vehicle_Jeep`, **not** children of `Chassis`. Nesting wheel `Rigidbody2D` objects under a moving parent `Rigidbody2D` causes double-transform feedback and Box2D instability.

---

## 2. Runtime Configuration & Upgrade Readiness (`VehicleSuspension.cs`)

`VehicleSuspension.ApplyConfig(VehicleConfig)` synchronizes all `WheelSuspensionSlot` entries from `VehicleConfig` on initialization and reset:

- Configures wheel `Rigidbody2D` (`Dynamic`, `Interpolate`, `Continuous` collision detection, mass `0.5`, gravity scale `1.0`, linear damping `0.02`, angular damping `0.05`).
- Configures wheel `CircleCollider2D` (`radius = 0.38`, `sharedMaterial = PM_Tire_Default`).
- Configures each `WheelJoint2D`'s `anchor`, `connectedAnchor`, `enableCollision = false`, `frequency`, `dampingRatio`, and `angle`.
- Exposes `ApplyUpgradeMultipliers(float frequencyMultiplier, float dampingMultiplier)` (clamped to safe Box2D ranges: frequency `1–20 Hz`, damping ratio `0.1–1.5`) so Phase 11 Suspension Upgrades modify stiffness and stability cleanly without mutating the source `VehicleConfig` asset.
- Exposes `GetSuspensionDisplacement(WheelRole)` reading `WheelJoint2D.jointTranslation` for telemetry and future suspension sound/particle triggers.

---

## 3. Dynamic Suspension Visuals (`VehicleVisualController.cs`)

To make suspension compression and rebound visually legible without adding extra physics joints:

- `FrontSuspensionMount` (`0.95, -0.05`) and `RearSuspensionMount` (`-0.95, -0.05`) sit on `Chassis`.
- `SPR_VEH_Jeep_Suspension.png` (`128 × 256` px, `100 PPU`, rest length `2.56` world units) is imported with a **top-center pivot `(0.5, 1.0)`**.
- Each `LateUpdate()`, `VehicleVisualController` anchors each strut visual at its chassis mount, rotates it toward the live wheel center (`Atan2(delta.y, delta.x) * Rad2Deg + 90°`), and scales its `Y` axis proportionally (`distance / 2.56`, clamped `[0.08, 1.5]`) so springs visually compress on landings and extend over crests.

---

## 4. Stability Safeguards

- **Low Center of Mass:** `centerOfMassOffset = (0, -0.15)` lowers roll-over tendency while still allowing playful wheelies and airborne flips.
- **No Bounce Materials:** `PM_Tire_Default` (`bounciness: 0`, `friction: 1.0`) and `PM_Ground_Default` (`bounciness: 0`, `friction: 0.9`) ensure landings are absorbed purely by `WheelJoint2D` springs rather than elastic collider rebounds.
- **Continuous Collision Detection:** Both chassis and wheels use `CollisionDetectionMode2D.Continuous` and `RigidbodyInterpolation2D.Interpolate` to prevent high-speed landing tunneling into `EdgeCollider2D` terrain.
- **Clean Reset Sequencing:** `VehicleController.ResetPhysicsState` temporarily sets `simulated = false` on chassis and wheels, zeroes velocities, aligns all transforms to exact rest anchors, re-enables simulation, and reapplies `VehicleSuspension.ApplyConfig`, preventing residual joint spring explosions after overturning.
