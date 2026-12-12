# Vehicle Physics Design — Hill Climb Race

**Status:** **Phase 3 Core Driving & Suspension Implemented** (Roslyn compile & static integrity `PASS`; Unity Editor Play Mode verification & live tuning `NOT VERIFIED`) — Driver ragdoll physics & head-impact crash detection remain **Planned (Phase 7)**; stage gravity overrides remain **Planned (Phase 13)**.

For detailed Phase 3 implementation references, see:
- [VEHICLE_ARCHITECTURE.md](VEHICLE_ARCHITECTURE.md) — Prefab hierarchy, scripts, and `FixedUpdate` pipeline
- [SUSPENSION_SYSTEM.md](SUSPENSION_SYSTEM.md) — `WheelJoint2D` springs, damping, anchors, and strut visuals
- [VEHICLE_CONTROLS.md](VEHICLE_CONTROLS.md) — Keyboard (`Unity.InputSystem`) and multi-touch UI pedal controls
- [VEHICLE_TUNING.md](VEHICLE_TUNING.md) — Initial baseline vs. live tuning parameters and procedure
- [VEHICLE_TEST_TRACK.md](VEHICLE_TEST_TRACK.md) — Temporary 10-section physics evaluation scene

---

## 1. Baseline Engine Settings (Configured in Phase 1, Active in Phase 3)

- `Physics2D.gravity = (0, -9.81)` (stage-specific overrides planned in Phase 13, e.g., Moon low gravity).
- `Time.fixedDeltaTime = 0.02s` (50 Hz physics step).
- Collision layers active: `Ground (6)`, `VehicleBody (7)`, `VehicleWheel (8)`, `Driver (9)`.
- Internal collisions between `VehicleBody`, `VehicleWheel`, and `Driver` are disabled in `Physics2DSettings.asset`, and every `WheelJoint2D` sets `enableCollision = false`.

---

## 2. Vehicle Rig Architecture

### 2.1 Implemented in Phase 3 (`Vehicle_Jeep.prefab`)

- **Chassis (`VehicleBody [7]` layer):**
  - `Rigidbody2D` (`Dynamic`, `Interpolate`, `Continuous`, `mass = 2.0`, `linearDamping = 0.05`, `angularDamping = 0.15`, `centerOfMassOffset = (0, -0.15)`).
  - `PolygonCollider2D` with `PM_Chassis_Default` (`friction: 0.3`, `bounciness: 0.05`).
- **Front & Rear Wheels (`VehicleWheel [8]` layer — Non-Nested Siblings of `Chassis`):**
  - Independent `Rigidbody2D` (`Dynamic`, `Interpolate`, `Continuous`, `mass = 0.5`, `linearDamping = 0.02`, `angularDamping = 0.05`).
  - `CircleCollider2D` (`radius = 0.38`) with `PM_Tire_Default` (`friction: 1.0`, `bounciness: 0.0`).
  - Connected to `Chassis` via `WheelJoint2D` (`anchor = (±0.95, -0.52)`, `connectedAnchor = (0, 0)`, `enableCollision = false`, `frequency = 4.0 Hz`, `dampingRatio = 0.70`, `angle = 90°`).
  - `WheelGroundSensor` on each wheel sampling `Rigidbody2D.GetContacts` against `Ground (6)` with `0.08s` grace period and `minGroundNormalY = 0.15`.
- **Dynamic Suspension Struts & Separated Visuals (`VehicleVisualController`):**
  - Top-pivoted strut sprites aim and scale between chassis mount points and live wheel positions in `LateUpdate()`.
  - `DriverVisualRoot` (`DriverBody`, `DriverHeadPivot`, `DriverHead`) is separated from `BodyVisual` so Phase 7 can add physics joints without altering the Jeep rig.

### 2.2 Planned for Phase 7 (Driver Physics & Crash Detection)

- Separate Driver Torso and Head `Rigidbody2D` linked to `Chassis` via `HingeJoint2D` / `SpringJoint2D` with angle limits on the `Driver (9)` layer.
- Head `CircleCollider2D` triggers lethal `Ground` / `Hazard` crash detection when inverted or exceeding impact impulse thresholds.

---

## 3. Controls & Air Physics (Implemented in Phase 3)

- **Gas (`Throttle` `[0..1]`):** Progressively drives `WheelJoint2D` motors according to `DrivetrainMode` (`RearWheelDrive` default; `FrontWheelDrive`/`AllWheelDrive` supported) modulated by `torqueSpeedCurve`; disables motor above `maxForwardSpeed` for natural downhill coasting. While airborne (`VehicleGroundState.IsAirborne`), applies `+Z` nose-up pitch torque clamped to `maxAirAngularVelocity (220 deg/s)`.
- **Brake / Reverse (`Brake` `[0..1]`):** Progressively brakes all wheels (`targetMotorSpeed = 0`) while moving forward above `brakeToReverseSpeedThreshold (0.45 u/s)`, then transitions smoothly to controlled reverse (`maxReverseSpeed = 5 u/s`) with a `0.30 u/s` hysteresis band (`reverseExitSpeedThreshold = 0.75 u/s`). While airborne, applies `-Z` nose-down pitch torque.
- **Natural Coasting:** When neither pedal is pressed, `WheelJoint2D.useMotor` is set to `false` so wheels roll freely with physical resistance.
- **Unified Input (`HillRacing.Input`):** `VehicleInputRouter` combines `KeyboardVehicleInput` (`D`/`Right`, `A`/`Left`, `R` via New Input System `1.20.1`) and `TouchVehicleInput` (`PedalButton` multi-touch UI) using `VehicleInputResolver` (`BrakePriority` default).

---

## 4. Data-Driven Configuration (`VehicleConfig` — Implemented in Phase 3)

`Assets/_Game/Scripts/Configuration/VehicleConfig.cs` and `Assets/_Game/ScriptableObjects/Vehicles/Vehicle_Jeep_Default.asset` store all Phase 3 physics, suspension, drivetrain, torque curve, air control, ground detection, and input-priority parameters. Fuel capacity, burn rate, and Phase 11 upgrade stat curves will extend this data model in Phases 6 and 11.
