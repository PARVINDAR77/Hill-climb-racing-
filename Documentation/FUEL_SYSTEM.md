# Fuel System — Hill Climb Race

**Status:** Implemented (Phase 6 & Phase 8 HUD)  
**Primary Scripts:** `FuelController.cs`, `FuelCollectible.cs`, `FuelBarUI.cs`

---

## 1. Fuel Consumption Model

- Fuel consumption runs strictly on elapsed simulation time (`Time.deltaTime` while `GameplayRunState == Playing`), **never** tied to rendered frame count:
  ```text
  drain = (baseFuelDrainPerSecond + throttleFuelDrainPerSecond * throttle01) * deltaTime
  ```
- **Pause Behavior:** Fuel consumption halts completely when `GameplayRunState` is `Paused`, `Crashing`, `GameOver`, or `Restarting`.
- **Per-Vehicle Tuning & Upgrades:** Base `FuelCapacity`, `BaseFuelDrainPerSecond`, and `ThrottleFuelDrainPerSecond` live in each vehicle's `VehicleConfig`. Upgrading the **Drivetrain & Fuel** category increases effective runtime `FuelCapacity` up to `1.45×` via `VehicleRuntimeStats`.

---

## 2. Low-Fuel Warning, Refill & Exhaustion

- **Low-Fuel Warning:** Fires `LowFuelWarningTriggered` once whenever `NormalizedFuel <= 0.25f`, triggering the pulsing red `"LOW FUEL!"` indicator in `FuelBarUI`, a HUD toast warning, and `SoundEffectId.LowFuelWarning`.
- **Fuel Refill:** Collecting `FuelCollectible` restores `fuelRefillAmount` (`100` units by default), clamps cleanly to `MaxFuel`, clears the exhaustion timer, resets the low-fuel warning latch if above `25%`, and plays `SFX_FuelCollect` + red-gold pickup particles.
- **Fuel Exhaustion:** When `CurrentFuel` reaches `0`, the vehicle is allowed a `2.2s` coasting grace period (unless speed drops below `0.35 u/s`), giving players a dramatic chance to coast into a nearby fuel can before `FuelExhausted` triggers `CrashReason.OutOfFuel`.
