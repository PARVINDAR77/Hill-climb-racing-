# Driver Physics, Stunt & Crash System — Hill Climb Race

**Status:** Implemented (Phase 7)  
**Primary Scripts:** `DriverController.cs`, `StuntController.cs`, `CrashDetector.cs`

---

## 1. Lightweight Spring-Damped Driver Animation (`DriverController`)

- Drives separate `DriverBody` (torso) and `DriverHead` (head/helmet) transforms using a critically-tuned second-order spring (`springStiffness = 18`, `springDamping = 0.72`) fed by chassis forward and vertical acceleration.
- Reacts expressively to throttle wheelies, hard braking, jumps, and landings **without** unstable ragdoll jitter or joint explosions during rough off-road driving.
- Switches cleanly to a distinct crashed lean pose (`TriggerCrashPose()`) upon fatal head impact or overturn.

---

## 2. Unwrapped Stunt Tracking (`StuntController`)

- Tracks continuous airborne duration and **unwrapped continuous chassis Z rotation** via `Mathf.DeltaAngle(lastChassisAngleDeg, chassisAngleDeg)` every frame while airborne.
- Angle-wrapping across `+180° / -180°` never triggers false flips.
- **Back Flip (`+320°..+360°` CCW):** Queues a Back Flip award (`+1,000` coins default via `EconomyConfig`).
- **Front Flip (`-320°..-360°` CW):** Queues a Front Flip award (`+1,000` coins default).
- **Airtime (`>= 1.0s`):** Calculates `AirtimeBaseBonusCoins (250) + extraWholeSeconds * AirtimeBonusPerExtraSecond (250)`.
- **Safe-Landing Rule:** Pending air stunts are committed **once** when the vehicle lands cleanly while still in `Playing`. If the vehicle crashes before landing, `CancelActiveStunts()` discards uncommitted flips cleanly.

---

## 3. Crash Fairness (`CrashDetector`)

- `spawnGraceSeconds = 0.75s` prevents false crashes on initial spawn settle.
- Head ground contact queries `Physics2D.OverlapCircle(headPos, 0.28f, groundLayerMask)` and checks actual point velocity (`chassisRigidbody.GetPointVelocity(headPos)`), requiring `impactSpeed >= 2.6` or inverted chassis (`upDot < 0.05`) so gentle bumps never falsely kill the driver.
- Overturned runs require `|angle| >= 125°`, no grounded wheels, and low speed (`< 2.2`) sustained for `1.65s` before declaring `CrashReason.Overturned`.
