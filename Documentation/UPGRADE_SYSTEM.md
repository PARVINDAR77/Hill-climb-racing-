# Vehicle Roster & Upgrade System — Hill Climb Race

**Status:** Implemented (Phase 10)  
**Primary Scripts:** `UpgradeConfig.cs`, `VehicleRuntimeStats.cs`, `UpgradeManager.cs`, `UpgradeUI.cs`, `UpgradeCardUI.cs`, `GarageUI.cs`  
**Config Asset:** `Assets/_Game/ScriptableObjects/Configuration/UpgradeConfig_Default.asset`

---

## 1. Complete 10-Vehicle Roster (`ContentCatalog.asset`)

| # | Vehicle ID | Display Name | Unlock Cost | Drive Mode | Mass | Speed | Torque | Susp Freq | Air Torque | Fuel | Prefab |
|---:|---|---|---:|---|---:|---:|---:|---:|---:|---:|---|
| 1 | `jeep_default` | Hill Jeep | Free (`0`) | RWD (AWD @ Lv5) | 2.00 | 12.0 | 150 | 4.0 Hz | 18 | 100 | `Vehicle_Jeep.prefab` |
| 2 | `dirt_bike` | Trail Dirt Bike | `2,500` | RWD | 1.35 | 14.8 | 145 | 4.6 Hz | 26 | 85 | `Vehicle_DirtBike.prefab` |
| 3 | `tractor` | Farm Tractor | `5,000` | RWD (Big Rear) | 2.60 | 10.5 | 245 | 3.8 Hz | 14 | 125 | `Vehicle_Tractor.prefab` |
| 4 | `monster_truck` | Crusher Monster | `8,000` | AWD (Huge Tires) | 2.80 | 14.2 | 230 | 3.3 Hz | 17 | 115 | `Vehicle_MonsterTruck.prefab` |
| 5 | `bus` | Countryside Bus | `12,000` | RWD | 3.45 | 12.6 | 235 | 3.6 Hz | 13 | 145 | `Vehicle_Bus.prefab` |
| 6 | `race_car` | Apex Race Car | `15,000` | RWD (Stiff) | 1.95 | 19.2 | 210 | 6.0 Hz | 19 | 95 | `Vehicle_RaceCar.prefab` |
| 7 | `snowmobile` | Frost Snowmobile | `18,000` | AWD | 1.70 | 16.0 | 195 | 4.8 Hz | 23 | 105 | `Vehicle_Snowmobile.prefab` |
| 8 | `rally_car` | Turbo Rally Car | `20,000` | AWD | 2.10 | 17.6 | 220 | 5.0 Hz | 22 | 110 | `Vehicle_RallyCar.prefab` |
| 9 | `heavy_truck` | Titan Heavy Truck | `25,000` | AWD | 3.30 | 14.4 | 275 | 4.2 Hz | 15 | 140 | `Vehicle_HeavyTruck.prefab` |
| 10 | `electric_buggy` | Volt Electric Buggy | `30,000` | AWD (Electric) | 1.65 | 18.0 | 240 | 4.9 Hz | 25 | 130 | `Vehicle_ElectricBuggy.prefab` |

---

## 2. Four Upgrade Categories (10 Levels Each)

| Category | Max Level | Level 0→10 Multiplier Range | Runtime Gameplay Effect |
|---|---:|---|---|
| **Engine** | `10` | Torque `1.00×→1.65×`, Speed `1.00×→1.45×`, Motor RPM `1.00×→1.40×` | Faster hill climbs and higher top velocity |
| **Suspension** | `10` | Frequency `1.00×→1.32×`, Damping `1.00×→1.24×` (safe clamped) | Improved landing stability and crest control |
| **Tires** | `10` | Friction `1.00×→1.35×`, Throttle Response `1.00×→1.30×` | Better grip on Desert/Arctic slopes via runtime cloned `PhysicsMaterial2D` |
| **Drivetrain & Fuel** | `10` | Torque `1.00×→1.28×`, Fuel Tank `1.00×→1.45×`, Air Control `1.00×→1.25×` | Extended range, crisper flips, and **unlocks AWD at Level 5+** on RWD vehicles |

---

## 3. Non-Mutation & Cost Curve Guarantee

- `UpgradeConfig.GetUpgradeCost(category, currentLevel)` scales smoothly from `500` coins (`growthFactor = 1.48`, rounded to `50`-coin steps).
- `VehicleRuntimeStats.Build(...)` computes an immutable struct snapshot every run — **base `VehicleConfig` ScriptableObjects and `PM_Tire_Default` assets are never mutated at runtime**.
- `UpgradeManager.TryPurchaseUpgrade(...)` validates vehicle ownership, max-level cap, and `EconomyManager.TrySpendCoins`, persisting immediately via `SaveManager`.
