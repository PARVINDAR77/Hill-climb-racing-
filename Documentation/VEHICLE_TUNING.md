# Vehicle Physics Tuning Guide — Hill Climb Race

**Target Asset:** `Assets/_Game/ScriptableObjects/Vehicles/Vehicle_Jeep_Default.asset`  
**Physics Materials:** `Assets/_Game/PhysicsMaterials/PM_Tire_Default.physicsMaterial2D`, `PM_Chassis_Default.physicsMaterial2D`, `PM_Ground_Default.physicsMaterial2D`  
**Current Tuning Status:** **Initial Engineering Baseline Configured** — Live Unity Editor Play Mode tuning pass is **NOT VERIFIED** yet because an open Unity Editor instance holds `Temp/UnityLockfile`, preventing interactive Play Mode driving from this CLI session.

---

## 1. Initial vs. Final Tuned Physics Values

> **Honest Verification Note:** The "Initial Baseline" column reflects the mathematically derived starting values authored in `Vehicle_Jeep_Default.asset` and the 3 `PhysicsMaterial2D` assets. Because live interactive Play Mode driving has not yet been executed inside the Unity Editor, the "Final Tuned" column records `Pending Live Play Mode Pass` and should be updated directly in this table once the user drives `VehiclePhysicsTest.unity`.

| Parameter | Asset / Field | Initial Baseline | Final Tuned (Post Play Mode) | Engineering Rationale |
|---|---|---:|---|---|
| **World Gravity** | `Physics2DSettings.gravity` | `(0, -9.81)` | *Baseline (unchanged)* | Standard Earth-feel baseline; stage overrides deferred to Phase 13 |
| **Fixed Timestep** | `TimeManager.fixedDeltaTime` | `0.02 s` (50 Hz) | *Baseline (unchanged)* | Stable Box2D solver step suitable for 60 FPS Android mobile devices |
| **Chassis Mass** | `VehicleConfig.chassisMass` | `2.0` | *Pending live tuning* | `4:1` chassis-to-wheel mass ratio prevents wheel-joint solver oscillation |
| **Center of Mass** | `VehicleConfig.centerOfMassOffset` | `(0.0, -0.15)` | *Pending live tuning* | Slightly low COM resists accidental tip-overs while preserving wheelie/flip fun |
| **Chassis Damping** | `chassisLinearDamping` / `Angular` | `0.05` / `0.15` | *Pending live tuning* | Low linear drag for smooth coasting; mild angular drag calms pitch oscillation |
| **Wheel Mass (F / R)** | `frontWheelMass` / `rearWheelMass` | `0.5` / `0.5` | *Pending live tuning* | Heavy enough relative to chassis (`1/4` each) for rock-solid `WheelJoint2D` stability |
| **Wheel Radius (F / R)** | `frontWheelRadius` / `rearWheelRadius` | `0.38` / `0.38` | *Pending live tuning* | Matches `SPR_VEH_Jeep_*Wheel` (`256px` @ `100 PPU` × `0.30` scale = `0.768` dia.) |
| **Wheel Damping** | `wheelLinearDamping` / `Angular` | `0.02` / `0.05` | *Pending live tuning* | Allows natural free-rolling coasting when Gas is released |
| **Drivetrain Mode** | `drivetrainMode` | `RearWheelDrive` | *Pending live tuning* | Classic Hill Climb Jeep RWD feel (front wheel rolls freely; 4WD brakes all wheels) |
| **Max Motor Speed** | `maxMotorSpeed` | `1000 deg/s` | *Pending live tuning* | Equates to `~6.63 u/s` wheel rim speed at `r = 0.38` (capped below `maxForwardSpeed`) |
| **Max Motor Torque** | `maxMotorTorque` | `150` | *Pending live tuning* | Climbs `10°–30°` slopes smoothly without uncontrollable instant backflips on flat ground |
| **Torque Speed Curve** | `torqueSpeedCurve` | `(0, 1.0) → (0.55, 0.95) → (0.85, 0.72) → (1.0, 0.45)` | *Pending live tuning* | Strong low-end climbing torque tapering smoothly near top speed |
| **Acceleration Response** | `accelerationResponse` | `6.0` | *Pending live tuning* | Reaches full pedal torque in `~0.16s` for snappy yet non-jerky starts |
| **Braking Torque** | `brakingTorque` | `170` (`×0.7` per wheel across both wheels) | *Pending live tuning* | Progressive, confident stopping on flat and downhill sections |
| **Reverse Torque** | `reverseTorque` | `110` | *Pending live tuning* | Controlled reverse backing without sudden snap-spin |
| **Max Forward / Reverse Speed** | `maxForwardSpeed` / `maxReverseSpeed` | `12.0` / `5.0 u/s` | *Pending live tuning* | Prevents runaway acceleration while allowing natural downhill coasting |
| **Brake-to-Reverse Hysteresis** | `brakeToReverseSpeedThreshold` / `reverseExitSpeedThreshold` | `0.45` / `0.75 u/s` | *Pending live tuning* | `0.30 u/s` hysteresis band prevents flickering between Braking and Reversing near stop |
| **Forward Motor Sign** | `forwardMotorSpeedSign` | `-1` | *Verify in Play Mode!* | Clockwise wheel spin for rightward (`+X`) travel; flip to `+1` if Unity `WheelJoint2D` sign differs on your rig |
| **Suspension Frequency (F / R)** | `frontSuspensionFrequency` / `rear` | `4.0 Hz` / `4.0 Hz` | *Pending live tuning* | Playful off-road bounce with crisp hill conformity |
| **Suspension Damping (F / R)** | `frontDampingRatio` / `rear` | `0.70` / `0.70` | *Pending live tuning* | Absorbs jump landings cleanly without pogo oscillation |
| **Suspension Angle** | `suspensionAngle` | `90°` | *Pending live tuning* | Vertical strut travel |
| **Wheel Anchors (F / R)** | `frontWheelAnchorOffset` / `rear` | `(0.95, -0.52)` / `(-0.95, -0.52)` | *Pending live tuning* | `1.90`-unit wheelbase centered on Jeep wheel wells |
| **Air Rotation Torque** | `airRotationTorque` | `18.0` | *Pending live tuning* | Responsive mid-air nose leveling and intentional flips without twitchy over-rotation |
| **Max Air Angular Velocity** | `maxAirAngularVelocity` | `220 deg/s` | *Pending live tuning* | Hard cap prevents wild spinning after big ramps |
| **Air Control Response** | `airControlResponse` | `8.0` | *Pending live tuning* | Fast, smooth ramp-in of air torque |
| **Grounded Grace Period** | `groundedGracePeriod` | `0.08 s` | *Pending live tuning* | Prevents false airborne flickers over small bumps |
| **Min Ground Normal Y** | `minGroundNormalY` | `0.15` | *Pending live tuning* | Rejects near-vertical walls (`> ~81°`) as drivable ground |
| **Tire Physics Material** | `PM_Tire_Default` | `friction: 1.0`, `bounciness: 0.0` | *Pending live tuning* | High hill-climbing traction, zero elastic tire bounce |
| **Chassis Physics Material** | `PM_Chassis_Default` | `friction: 0.3`, `bounciness: 0.05` | *Pending live tuning* | Slides predictably on roof/bumper contact without snagging |
| **Ground Physics Material** | `PM_Ground_Default` | `friction: 0.9`, `bounciness: 0.0` | *Pending live tuning* | Consistent dirt/grass traction, zero bounce |

---

## 2. Recommended Live Play Mode Tuning Procedure

Open `Assets/_Game/Scenes/Development/VehiclePhysicsTest.unity`, press **Play**, and watch the top-left **DEV PHYSICS TELEMETRY** panel while driving through each section:

1. **Verify Motor Direction Sign (First 5 Seconds):**
   - Hold `D` / `Right Arrow` (Gas). Confirm the Jeep accelerates **rightward (`+X`)** and `Fwd` increases.
   - If the Jeep moves backward when pressing Gas, change `Vehicle_Jeep_Default.forwardMotorSpeedSign` from `-1` to `1` and retest (no code change required).
2. **Tune Flat Acceleration & Wheelie Behavior (Section 1, `x = -14..12`):**
   - If the nose lifts too easily on flat starts: lower `maxMotorTorque` (`150 → 120`), move `centerOfMassOffset.x` slightly forward (`0 → +0.10`), or lower `centerOfMassOffset.y` (`-0.15 → -0.22`).
   - If acceleration feels sluggish or top speed on flat ground is too slow (note `1000 deg/s × 0.38 r ≈ 6.63 u/s`): raise `maxMotorSpeed` toward `1300–1600 deg/s` and/or switch `drivetrainMode` to `AllWheelDrive` to compare feel.
3. **Tune Bump & Landing Suspension (Sections 2 & 9):**
   - If the chassis bottoms out harshly on landing: raise `frontSuspensionFrequency` / `rearSuspensionFrequency` (`4.0 → 5.0–6.0 Hz`).
   - If the Jeep bounces repeatedly after landing: raise `frontDampingRatio` / `rearDampingRatio` (`0.70 → 0.80–0.90`).
   - If the ride feels too stiff on small bumps: reduce frequency (`4.0 → 3.2–3.5 Hz`).
4. **Tune Hill Climbing (`10°`, `20°`, `30°`, `40°` — Sections 3–5 & 11):**
   - The starter Jeep should comfortably climb `10°` and `20°`, work meaningfully on `30°`, and naturally struggle/slip on the `40°` stress slope (leaving room for Phase 11 Engine/Tires/4WD upgrades to feel rewarding).
5. **Tune Mid-Air Balancing (Section 8 Jump Ramp):**
   - Adjust `airRotationTorque` (`12–25`) until Gas cleanly pitches the nose up for landing alignment and Brake brings the nose down smoothly without over-rotating on tap inputs.
6. **Record Final Tuned Numbers:**
   - Update the "Final Tuned" column in Section 1 above and document why each adjustment was made.
