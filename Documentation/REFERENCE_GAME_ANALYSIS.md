# Reference Game Analysis — Hill Climb Racing (Public Functional & Visual Reference)

**Last Updated:** 2026-12-04  
**Reference Subject:** *Hill Climb Racing* (Fingersoft — publicly accessible gameplay footage, store screenshots, and documented player-facing mechanics).  
**Originality Policy:** No proprietary source code, binaries, internal physics parameters, copyrighted textures, audio files, or branding were accessed, decompiled, or extracted. Every observation below distinguishes **Directly Observed Public Behavior**, **Inferred Design Mechanics**, and **Original Implementation Decisions** for *Hill Climb Race*.

> **Observation Limitation Note:** Live game execution and network browsing are not used during automated workspace implementation; analysis is based on well-established publicly documented gameplay behavior and visual structure of classic 2D side-scrolling hill racing games, with all numeric physics, economy, and UI parameters authored independently and tuned through our own tests.

---

## 1. Application Startup

| Category | Publicly Observed Behavior | Inferred Design Goal | Original Implementation Decision (*Hill Climb Race*) |
|---|---|---|---|
| **Splash Screen** | Short full-screen landscape studio logo fade-in/out on a clean backdrop before loading begins. | Immediate branding & clean cold-launch masking without blocking player flow. | Original placeholder studio branding (*Apex Trail Studios*) in `SplashScreenController` (Phase 2), smooth configurable fade curves (`LoadingScreenConfig.asset`), zero Fingersoft branding. |
| **Loading Screen** | Landscape cartoon scene showcasing a vehicle on hills with game logo and progress bar before reaching the menu. | Builds anticipation while masking scene/asset initialization. | 14-layer animated cartoon countryside scene with separated `LoadingVehicle.prefab`, rotating gameplay tips, and truthful weighted `SceneLoadingService` async loading (`Bootstrap → Splash → Loading → MainMenu`). |
| **Restart Flow** | Retrying a run reloads gameplay quickly without replaying cold-boot studio logos. | Minimizes friction between short arcade runs. | `GameplayController.RestartRun()` resets terrain, collectibles, physics, fuel, distance, stunts, and camera in-place inside `Gameplay.unity` without returning to `Bootstrap`. |

---

## 2. Main Menu, Garage & Stage Selection

| Category | Publicly Observed Behavior | Inferred Design Goal | Original Implementation Decision (*Hill Climb Race*) |
|---|---|---|---|
| **Main Menu** | Persistent top coin balance, big high-contrast Play CTA, tab/carousel access to Stages, Vehicles, Upgrades/Garage, and Settings. | One-tap access to the next run while keeping progression goals visible. | `MainMenu.unity` driven by `MainMenuController` inside `SafeAreaController`: original logo, live coin counter, selected vehicle & stage preview cards, large green Play button, plus reusable Vehicles, Stages, Garage, and Settings panels. |
| **Vehicle Selection** | Horizontal card list/carousel displaying vehicle silhouette, name, lock icon + coin cost or equipped highlight. | Encourages saving coins for new vehicles with distinct handling. | Data-driven `VehicleSelectionUI` + `VehicleSelectionCard.prefab` populated from `ContentCatalog.Vehicles` (10 original vehicles with stat bars, unlock purchase validation, and equip persistence). |
| **Garage / Upgrades** | Active vehicle preview with 4 upgrade tiles (Engine, Suspension, Tires, Drivetrain/4WD/Fuel), level progress pips, next cost, and MAX indicator. | Clear short-term coin sink giving tangible performance improvements between runs. | `GarageUI` + `UpgradeUI` + `UpgradeCard.prefab` reading `UpgradeConfig` (10 levels per category), previewing computed `VehicleRuntimeStats` without mutating base `VehicleConfig` assets. |
| **Stage Selection** | Stage cards with biome preview thumbnail, stage name, best distance record, and coin unlock cost. | Motivates replayability by unlocking varied physics environments (e.g., low-gravity moon, slippery ice). | Data-driven `StageSelectionUI` + `StageSelectionCard.prefab` populated from `ContentCatalog.Stages` (6 distinct biomes: Countryside, Desert, Arctic, Moon, Highway, Cave) with per-stage best distance records. |

---

## 3. Core Gameplay, Vehicle Physics & Controls

| Category | Publicly Observed Behavior | Inferred Design Goal | Original Implementation Decision (*Hill Climb Race*) |
|---|---|---|---|
| **Screen Positioning** | Vehicle sits near the left-third horizontally (~30–35%) and mid-lower vertically (~40–45%) so upcoming hills fill the right ~65% of the screen. | Maximizes player reaction time for hills, valleys, and fuel cans while keeping bottom pedals clear. | `GameplayCameraController` (`vehicleViewportX = 0.30`, `vehicleViewportY = 0.45`), smooth velocity look-ahead (`+3.0` to `+5.0` units), speed & airborne zoom (`4.6`–`7.5`), and terrain-aware vertical framing (Phase 5). |
| **Two-Pedal Controls** | Large bottom-right Gas pedal and bottom-left Brake/Reverse pedal; pressing pedals mid-air pitches the chassis (Gas pitches nose up / counter-clockwise, Brake pitches nose down / clockwise). | Accessible two-thumb mobile gameplay with high skill ceiling for landing angles and flips. | Multi-touch `PedalButton` controls + keyboard (`D`/`→` Gas, `A`/`←` Brake, `R` Reset, `Esc` Pause) via New Input System `1.20.1`, unified `VehicleInputRouter`, `WheelMotorController`, and `AirRotationController` (Phase 3). |
| **Suspension & Hills** | Exaggerated bouncy-yet-controllable independent wheel suspension that visibly compresses on landings and wheelies on steep climbs. | Tactile, readable physics feedback that makes every bump entertaining. | Non-nested sibling `Rigidbody2D` chassis + wheels linked via `WheelJoint2D` (`frequency`, `dampingRatio`), dynamic strut visuals, and deterministic continuous `EdgeCollider2D` terrain with ghost points (Phases 3–4). |
| **Coins & Fuel** | Arcs and hill-following trails of coins (5/25/100/500 tiers) plus periodic bright red fuel cans spaced reliably so skilled driving can keep going. | Drives risk-reward line selection and enforces forward momentum via fuel pressure. | `CollectibleSpawner` synced to `TerrainChunk` lifecycle using `ITerrainQueryService`: coin rows/hills/valleys/jump-arcs plus guaranteed reachable fuel cans every `60–120m` (Phase 6). |
| **Stunts & Crashes** | Airtime and full 360° flips award instant coin bonus popups; hitting the driver's head hard on the ground ("driver down") or running out of fuel ends the run. | Rewards stylish jumping while creating clear fail states that stay fair on normal bumps. | `DriverController` (spring-damped head/torso inertia + head impact sensor), `StuntController` (unwrapped `DeltaAngle` flip tracking + airtime rewards), and `CrashDetector` with grace periods & overturned timer (Phase 7). |

---

## 4. Results / Game Over Screen

| Category | Publicly Observed Behavior | Inferred Design Goal | Original Implementation Decision (*Hill Climb Race*) |
|---|---|---|---|
| **Game-Over Presentation** | Immediate summary showing crash reason (Driver Down / Out of Fuel), distance reached, best distance, coins collected, stunt bonuses, total earnings, and clear Retry / Garage / Menu buttons. | Celebrates progress even on short runs and channels players straight into upgrading or retrying. | `GameOverController` commits rewards **strictly once** (`RewardsCommitted` idempotency guard) to `EconomyManager` & `SaveManager`, then displays `GameOverUI` with Retry, Garage (deep-links to Garage tab), and Main Menu actions. |

---

## 5. Visual Environment & Biome Variety

| Category | Publicly Observed Behavior | Inferred Design Goal | Original Implementation Decision (*Hill Climb Race*) |
|---|---|---|---|
| **Color Hierarchy** | Bright readable cartoon palettes where desaturated sky/mountains/hills sit softly behind high-contrast grass/surface caps and vibrant vehicles/collectibles. | Instant silhouette clarity at high speed on small phone screens. | 6 original biome palettes (`Countryside`, `Desert`, `Arctic`, `Moon`, `Highway`, `Cave`) with strict Z-depth layering behind opaque `SoilMesh` (`Z = 0.2`) and consistent parallax factors (`0.00` sky → `0.60` background trees → `1.00` terrain). |
| **Stage Mechanics** | Distinct friction and gravity across biomes (e.g., icy Arctic traction, low-gravity Moon airtime, fast Highway). | Makes every unlocked stage feel mechanically unique, not merely reskinned. | `StageConfig` drives per-stage `TerrainConfig`, `EnvironmentPrefab`, `SurfacePhysicsMaterial`, and `GravityY` (safely applied on stage load and restored to `-9.81` on exit/switch). |
