# Vehicle Architecture — Hill Climb Race

**Phase:** Phase 3 — Vehicle Physics, Suspension, Driving Controls & Playable Prototype  
**Engine:** Unity `6000.6.12f1` (URP `17.6.0`, Unity 2D Physics, Unity Input System `1.20.1`)  
**Status:** Implemented (Roslyn compile & static asset/YAML integrity verified; Unity Editor Play Mode verification pending)

---

## 1. Design Principles

- **Reusable Multi-Vehicle Foundation:** Every vehicle uses the same modular component stack (`VehicleController`, `VehicleSuspension`, `WheelMotorController`, `VehicleGroundState`, `AirRotationController`, `VehicleVisualController`) parameterized entirely through a `VehicleConfig` ScriptableObject (`Assets/_Game/ScriptableObjects/Vehicles/`).
- **Non-Nested Wheel Physics Hierarchy:** `FrontWheel` and `RearWheel` are direct siblings of `Chassis` under `Vehicle_Jeep` (never children of `Chassis`). All physics transforms remain at unit scale `(1, 1, 1)` to avoid Box2D compound scaling bugs; visual sprites live on dedicated child transforms (`BodySprite`, `WheelSprite`, `StrutSprite`).
- **Physics vs. Pure Logic Separation:** Pure C# decision logic (`VehicleDriveLogic`, `VehicleInputResolver`, `VehicleInputState`) has zero `MonoBehaviour` coupling and is fully unit-tested in EditMode. All rigidbody/joint mutations run strictly inside `FixedUpdate()` (`Time.fixedDeltaTime = 0.02s`).
- **Strict Layer Isolation:** `Chassis` sits on `VehicleBody (7)`, wheels sit on `VehicleWheel (8)`, and `DevelopmentTestTrack` sits on `Ground (6)`. The 2D collision matrix disables `VehicleBody` ↔ `VehicleWheel`, `VehicleWheel` ↔ `VehicleWheel`, and `Driver` ↔ vehicle collisions, and every `WheelJoint2D` enforces `enableCollision = false`.

---

## 2. Actual `Vehicle_Jeep.prefab` Hierarchy

Asset path: `Assets/_Game/Prefabs/Vehicles/Vehicle_Jeep.prefab` (18 GameObjects, root `fileID: 100001`).

```text
Vehicle_Jeep (Layer: Default, Scale: 1,1,1)
│   Components: VehicleController, VehicleSuspension, WheelMotorController,
│               VehicleGroundState, AirRotationController, VehicleVisualController
│
├── Chassis (Layer: VehicleBody [7], Scale: 1,1,1)
│   │   Components: Rigidbody2D (Dynamic, Mass 2.0, Interpolate, Continuous),
│   │               PolygonCollider2D (PM_Chassis_Default),
│   │               WheelJoint2D [Front] -> connectedBody: FrontWheel, enableCollision: false,
│   │               WheelJoint2D [Rear]  -> connectedBody: RearWheel,  enableCollision: false
│   ├── BodyVisual (Sorting: Vehicle / Order 10)
│   │   └── BodySprite (SpriteRenderer: SPR_VEH_Jeep_Body, Scale: 0.406,0.406,1)
│   ├── DriverVisualRoot (Separated for Phase 7 physics ragdoll/joints)
│   │   ├── DriverBody (SpriteRenderer: SPR_CHAR_Driver_Body, Sorting: Driver / Order 1)
│   │   └── DriverHeadPivot
│   │       └── DriverHead (SpriteRenderer: SPR_CHAR_Driver_Head, Sorting: Driver / Order 2)
│   ├── FrontSuspensionMount (Local: 0.95, -0.05, 0)
│   ├── RearSuspensionMount  (Local: -0.95, -0.05, 0)
│   ├── SuspensionVisuals
│   │   ├── FrontStrutVisual (SpriteRenderer: SPR_VEH_Jeep_Suspension, Pivot top-center, Sorting: Vehicle / Order 5)
│   │   └── RearStrutVisual  (SpriteRenderer: SPR_VEH_Jeep_Suspension, Pivot top-center, Sorting: Vehicle / Order 5)
│   └── CameraTarget (Local: 0, 0.35, 0)
│
├── FrontWheel (Layer: VehicleWheel [8], Local: 0.95, -0.52, 0, Scale: 1,1,1)
│   │   Components: Rigidbody2D (Dynamic, Mass 0.5, Interpolate, Continuous),
│   │               CircleCollider2D (Radius 0.38, PM_Tire_Default),
│   │               WheelGroundSensor (Role: Front)
│   └── FrontWheelVisual (SpriteRenderer: SPR_VEH_Jeep_FrontWheel, Scale: 0.30,0.30,1, Sorting: Vehicle / Order 20)
│
└── RearWheel (Layer: VehicleWheel [8], Local: -0.95, -0.52, 0, Scale: 1,1,1)
    │   Components: Rigidbody2D (Dynamic, Mass 0.5, Interpolate, Continuous),
    │               CircleCollider2D (Radius 0.38, PM_Tire_Default),
    │               WheelGroundSensor (Role: Rear)
    └── RearWheelVisual (SpriteRenderer: SPR_VEH_Jeep_RearWheel, Scale: 0.30,0.30,1, Sorting: Vehicle / Order 20)
```

---

## 3. Component Responsibilities

| Script | Namespace | Responsibility |
|---|---|---|
| `VehicleConfig` | `HillRacing.Configuration` | ScriptableObject containing all tunable chassis, wheel, engine, drivetrain, torque curve, suspension, air-control, ground-detection, and input-priority parameters, plus `Validate(out string)` and `CreateRuntimeInstance(...)`. |
| `VehicleController` | `HillRacing.Vehicles` | Top-level vehicle coordinator. Initializes all subsystems from `VehicleConfig`, orchestrates the deterministic `FixedUpdate` pipeline (`Input → GroundState → WheelMotor → AirRotation`), exposes speed/angle telemetry, supports test input overrides, and provides clean `ResetPhysicsState`. |
| `VehicleSuspension` | `HillRacing.Physics` | Owns `WheelSuspensionSlot[]` (supports 2+ wheels), configures wheel `Rigidbody2D`, `CircleCollider2D`, `PhysicsMaterial2D`, and `WheelJoint2D` springs/dampers/anchors, exposes upgrade hooks (`ApplyUpgradeMultipliers`), and reports live `jointTranslation`. |
| `WheelMotorController` | `HillRacing.Physics` | Bridges `VehicleDriveLogic` to each `WheelJoint2D` motor. Applies drivetrain selection (`RearWheelDrive`, `FrontWheelDrive`, `AllWheelDrive`), torque-vs-speed curve multiplier, 4-wheel braking distribution, and natural coasting (`useMotor = false`). |
| `VehicleDriveLogic` | `HillRacing.Physics` | Pure C# state machine for progressive throttle/brake ramping, forward/reverse speed-cap math (`ComputeSpeedLimitedMotorSpeed`), brake-to-reverse hysteresis, natural coasting, drivetrain wheel filtering, and airborne torque calculation (`ComputeAirControlTorque`). |
| `WheelGroundSensor` | `HillRacing.Physics` | Zero-allocation per-wheel contact sampler using `Rigidbody2D.GetContacts(ContactPoint2D[8])` filtered by `Ground` layer mask, non-trigger colliders, and minimum surface normal `Y`, with configurable grace timer (`0.08s`). |
| `VehicleGroundState` | `HillRacing.Physics` | Aggregates all wheel sensors into `VehicleContactState` (`Airborne`, `FrontOnly`, `RearOnly`, `AllGrounded`, `PartiallyGrounded`), `IsAnyWheelGrounded`, `IsAirborne`, and `AverageGroundNormal`. |
| `AirRotationController` | `HillRacing.Physics` | Applies smoothed chassis `AddTorque` while airborne (`+Z` nose-up on Gas, `-Z` nose-down on Brake) with angular velocity clamping (`MaxAirAngularVelocity`). |
| `VehicleVisualController` | `HillRacing.Vehicles` | Updates dynamic suspension strut transforms (anchor-to-wheel orientation and length scaling) and subtle visual-only driver head inertia in `LateUpdate()`. |
| `VehicleSpawner` | `HillRacing.Vehicles` | Instantiates `VehicleConfig.VehiclePrefab` at `VehicleSpawnPoint`, initializes it with `VehicleInputRouter`, wires `DevelopmentFollowCamera` and `VehicleDebugOverlay`, and supports clean `RespawnActiveVehicle()`. |
| `VehicleResetController` | `HillRacing.Vehicles` | Listens for keyboard `R` or UI Reset button via `VehicleInputRouter.ConsumeResetRequest()` and auto-resets if the vehicle falls below `fallOutOfBoundsY (-20)`. |

---

## 4. `FixedUpdate` Execution Flow

```text
VehicleController.FixedUpdate()
  1. Read resolved VehicleInputState from VehicleInputRouter (or test override)
  2. VehicleGroundState.Evaluate(fixedDeltaTime)
       └── WheelGroundSensor.SampleContacts() on FrontWheel & RearWheel
  3. Compute chassis ForwardSpeed = Dot(chassis.linearVelocity, chassis.transform.right)
  4. WheelMotorController.StepMotor(config, input, forwardSpeed, fixedDeltaTime)
       └── VehicleDriveLogic.Evaluate(...) -> apply JointMotor2D / useMotor to WheelJoint2Ds
  5. AirRotationController.StepAirControl(config, input, groundState.IsAirborne, fixedDeltaTime)
       └── AddTorque & clamp angularVelocity when airborne
```

Visual suspension struts and lightweight driver head tilt update separately in `VehicleVisualController.LateUpdate()` using interpolated rigidbody positions so rendering remains smooth at 60+ FPS.

---

## 5. Extension Hooks for Future Phases

- **Additional Vehicles (Phase 13):** Create a new prefab following the same `Chassis` + sibling `Wheel` structure (supporting 2, 3, or more `WheelSuspensionSlot` entries) and author a new `VehicleConfig` asset.
- **Upgrades (Phase 11):** `VehicleSuspension.ApplyUpgradeMultipliers(freqMult, dampMult)` is already implemented; motor torque, tire grip, and fuel capacity will scale cleanly from `VehicleConfig`.
- **Driver Physics & Crash Detection (Phase 7):** `DriverVisualRoot` (`DriverBody`, `DriverHeadPivot`, `DriverHead`) is already separated from `BodyVisual` and rendered on the `Driver` sorting layer so Phase 7 can add `HingeJoint2D`/`SpringJoint2D` and head-impact crash sensors without rebuilding the Jeep prefab.
