# Vehicle Physics System — Hill Climb Race

**Last Updated:** 2026-12-05

---

## 1. System Purpose
Deliver responsive, arcade-friendly 2D hill climbing vehicle dynamics using Unity Physics2D (`Rigidbody2D`, `WheelJoint2D`, `CircleCollider2D`, `PolygonCollider2D`, `PhysicsMaterial2D`) with zero direct transform driving, full ScriptableObject tunability, and upgrade-driven runtime stats.

## 2. Architecture
- **Physics Simulation Loop (`FixedUpdate` only):** `VehicleController` reads cached `VehicleInputState` from `VehicleInputRouter`, evaluates wheel ground contacts (`VehicleGroundState`), computes `JointMotor2D` speed/torque (`WheelMotorController` + `VehicleDriveLogic`), applies physically scaled grounded traction assist (when fuel is available), and applies mid-air / 1-wheel crest rotation torque (`AirRotationController`).
- **Visual Sync (`LateUpdate`):** `VehicleVisualController` stretches suspension strut sprites between chassis mounts and live wheel positions; `DriverController` drives second-order spring-damped torso/head nod and checks head-ground overlap in `FixedUpdate`.
- **Immutable Config + Runtime Modifiers:** `VehicleConfig` assets are never mutated at runtime. `UpgradeManager.ComputeRuntimeStats(VehicleConfig)` produces a fresh `VehicleRuntimeStats` struct applied via `VehicleController.ApplyRuntimeStats`.

## 3. Script Responsibilities
- `Assets/_Game/Scripts/Vehicles/VehicleController.cs` — Master vehicle coordinator, chassis `Rigidbody2D` setup, `SetControlsEnabled`, `SetEngineFuelAvailable` (fuel cutoff coasting), `ApplyRuntimeStats`, `ResetPhysicsState`, grounded traction assist.
- `Assets/_Game/Scripts/Physics/VehicleSuspension.cs` — Configures `WheelJoint2D` frequency, damping ratio, anchor, wheel mass/radius, and runtime upgrade multipliers (`Suspension`, `Tires`).
- `Assets/_Game/Scripts/Physics/WheelMotorController.cs` & `VehicleDriveLogic.cs` — Computes target `JointMotor2D` angular velocity & torque for Accelerate, Brake, Reverse, and Coasting modes (`RearWheelDrive`, `FrontWheelDrive`, `AllWheelDrive`) with brake-to-reverse transition threshold.
- `Assets/_Game/Scripts/Physics/VehicleGroundState.cs` & `WheelGroundSensor.cs` — Per-wheel contact detection with `0.03 s` grace window and `minGroundNormalY` slope filtering.
- `Assets/_Game/Scripts/Physics/AirRotationController.cs` — Responsive mid-air nose-up (Gas) / nose-down (Brake) flip torque (`34–62 N·m`, `360–500 deg/s`) plus 1-wheel crest pitch assist.
- `Assets/_Game/Scripts/Configuration/VehicleConfig.cs` & `Assets/_Game/Scripts/Upgrades/VehicleRuntimeStats.cs` — ScriptableObject configuration & computed runtime stat container guaranteeing motor-speed headroom (`>= 1.15×` required wheel angular speed).

## 4. Tuned 10-Vehicle Roster (`BUG-014` Balanced Speeds)

| Vehicle | Base Speed (`m/s` / `km/h`) | Lv5 Engine Max (`km/h`) | Drivetrain | Motor Headroom |
|---|---:|---:|---|---:|
| Tractor (`Vehicle_Tractor_Config`) | `9.2` / `33.1` | `53.7` | AWD | `1.17×` |
| Tour Bus (`Vehicle_Bus_Config`) | `10.2` / `36.7` | `59.5` | RWD | `1.16×` |
| Hill Jeep (`Vehicle_Jeep_Default`) | `10.5` / `37.8` | `61.2` | AWD | `1.17×` |
| Heavy Truck (`Vehicle_HeavyTruck_Config`) | `11.0` / `39.6` | `64.2` | AWD | `1.16×` |
| Monster Truck (`Vehicle_MonsterTruck_Config`) | `11.5` / `41.4` | `67.1` | AWD | `1.17×` |
| Dirt Bike (`Vehicle_DirtBike_Config`) | `12.2` / `43.9` | `71.2` | RWD | `1.16×` |
| Snowmobile (`Vehicle_Snowmobile_Config`) | `12.5` / `45.0` | `72.9` | AWD | `1.16×` |
| Rally Car (`Vehicle_RallyCar_Config`) | `13.5` / `48.6` | `78.7` | AWD | `1.16×` |
| Electric Buggy (`Vehicle_ElectricBuggy_Config`) | `13.8` / `49.7` | `80.5` | AWD | `1.16×` |
| Race Car (`Vehicle_RaceCar_Config`) | `14.8` / `53.3` | `86.3` | RWD (AWD Lv3) | `1.15×` |

## 5. Dependencies & Prefab Structure (`Assets/_Game/Prefabs/Vehicles/Vehicle_*.prefab`)
- **Root (`Layer 7: VehicleBody`):** `VehicleController`, `VehicleSuspension`, `WheelMotorController`, `VehicleGroundState`, `AirRotationController`, `VehicleVisualController`, `DriverController`.
- **Children:** `Chassis` (`Rigidbody2D` Dynamic + Continuous + Interpolate, `PolygonCollider2D`, `2× WheelJoint2D`, `BodySprite`, `DriverAnchor → DriverBody + DriverHead`, `FrontStrutAnchor`, `RearStrutAnchor`, `FrontSuspensionVisual`, `RearSuspensionVisual`, `ExhaustAnchor`, `CameraTarget`), `FrontWheel` & `RearWheel` (`Layer 8: VehicleWheel`, `Rigidbody2D`, `CircleCollider2D`, `WheelSprite`, `GroundContactSensor`).
- **Physics Materials:** `PM_Tire_Default.physicsMaterial2D` (`friction: 1.65`), `PM_Chassis_Default.physicsMaterial2D`, `PM_Ground_Default.physicsMaterial2D` (`friction: 1.35`), plus biome-specific ground materials (`Arctic` low-grip ice, `Desert` sand, etc.).

## 6. Inspector Configuration & Integration
- Tune all mass, torque, suspension frequency/damping, center of mass, air torque, and fuel drain fields in `Assets/_Game/ScriptableObjects/Vehicles/Vehicle_*.asset`.
- Upgrade multipliers live in `Assets/_Game/ScriptableObjects/Configuration/UpgradeConfig_Default.asset` (`1.62×` speed, `1.75×` torque, `1.72×` motor speed, `1.40×` grip, `1.35×` accel).

## 7. Testing Instructions
- EditMode: `VehicleConfigTests`, `VehicleDriveLogicTests`, `EconomyAndUpgradeTests` (verifies non-mutating upgrades and zero motor-speed choke).
- PlayMode: `VehiclePhysicsPlayModeTests`, `CoreGameplayLoopPlayModeTests`.
- Manual: Drive uphill, launch off Medium/Hard crests, hold Brake/Gas in mid-air for Back/Front Flips, run out of fuel on a downhill slope and verify coasting + Fuel Can recovery.

## 8. Known Limitations
- PlayMode physics tests and mobile device feel checks for `BUG-014` require interactive Unity Editor execution / APK rebuild.
