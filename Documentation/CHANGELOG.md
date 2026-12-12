# Changelog — Hill Climb Race

All notable project changes are recorded chronologically by phase.

---

## [Realistic AAA 3-Layer Map Overhaul & Buried-Horizon Pivot Fix (`BUG-023`)] — 2026-12-05

### Fixed & Upgraded
- **Fixed Buried Horizons on All 5 Unlockable Maps (`15` `.meta` files, all 6 `Environment_*_Default.asset`):**
  - Fixed the root cause hiding all distant mountains, canyon mesas, arctic glaciers, lunar crater rims, sunset city skylines, and cavern arches below the road: updated all `15` unlockable parallax `.meta` files (`Arctic`, `Cave`, `Desert`, `Highway`, `Moon` `Distant`/`FarHills`/`NearHills`) from `alignment: 9, spritePivot: {0.5, 0.5}` to `alignment: 7, spritePivot: {0.5, 0}` while strictly preserving every GUID.
  - Raised `maxTextureSize: 2048` on all `6` panoramic skies and all `3` Countryside parallax layers so every backdrop renders at crisp native HD instead of downscaled `1024`.
  - Calibrated all `6` `Environment_*_Default.asset` configs to clear 3-layer horizon staging (`verticalOffset -5.4 / -5.0 / -4.6`, `uniformScale 1.15 / 1.08 / 1.02`) and gentle vertical parallax (`0.025 / 0.05 / 0.09 / 0.14`) so mountains remain grand and grounded even across `±20 m` hill climbs and deep valleys.
- **Full Semi-Realistic Painterly Art Overhaul Across All 6 Maps (`44` Assets):**
  - **6 Panoramic `2048×1024` Widescreen Skies (`SPR_ENV_*_SkyGradient.png`):** Sunlit golden-hour alpine sky, desert golden haze, starry polar Aurora Borealis, deep-space cosmos with photorealistic circular Earthrise, coastal twilight-coral sunset, and subterranean stalactite cathedral cavern vault with volumetric bioluminescent shafts.
  - **18 Horizontally-Seamless 3-Layer Parallax Landscapes (`SPR_ENV_*_{Distant,FarHills,NearHills}.png`, `2048×1024`):** Snow-capped Swiss Alps / alpine pine foothills / farm-fence meadows; Monument Valley red mesas / golden sand dunes / sandstone outcrops; jagged Arctic peaks / turquoise glacier shelves / snowbanks; stark-lit lunar massifs / terraced craters / basalt ridges; Golden-Gate coastal skyline / sunset highway viaducts / backlit coastal cliffs; colossal limestone cavern arches / stalagmite ridges / glowing amethyst & teal crystal ledges — all chroma-keyed, 3 px de-spilled, and wrap-blended for zero seams or color fringes.
  - **6 Seamless 2D Realistic Soil Cutaways (`TEX_TER_*_Soil.png`, `512×512`, `soilTextureTiling 0.21`) & 6 Textured Surface Caps (`TEX_TER_*_Cap.png` / `Grass.png`, `512×128`):** Rich rocky alpine earth + lush tufted grass, stratified red canyon sandstone + dusty trail cap, fractured turquoise glacial permafrost + sparkling snow crust, basalt lunar regolith + dusty moon crust, weathered concrete highway bridge piers + yellow-striped dark asphalt road deck, and geode-studded obsidian cavern rock + bioluminescent-flecked stone cap.
  - **8 Countryside Volumetric Clouds & Ground Props:** Upgraded `Cloud_01..04`, `Tree_Small`, `GrassCluster`, `Flowers`, and mossy `Stone` to crisp semi-realistic painted sprites (`maxTextureSize 256–512`, matching world PPU).
- **Aspect-Preserving Skies & Realistic Rigid Roadside Props (`ParallaxController.cs`, `TerrainDecorationSpawner.cs`, `VegetationController.cs`):**
  - Updated `ParallaxController.UpdateSkyCoverage` to use aspect-preserving uniform cover scaling for panoramic `2:1` skies so circular suns and Earthrise never squash into ovals on `16:9` or `20:9` phones.
  - Updated `TerrainDecorationSpawner.cs` and `VegetationController.cs` so rigid landmarks (`Stone`, `Rock`, `Crystal`, `Stalagmite`, `IceShard`, `Cactus`, `Lamp`, `Sign`, `Beacon`) never sway like grass and tall roadside landmarks stand naturally upright on steep hills (`maxDecorationSlopeDegrees: 34`).

---

## [Harder Skill-Based Hill Climb Racing Difficulty Tuning (`BUG-022`)] — 2026-12-05

### Tuned & Hardened
- **Steeper, Choppier, Faster-Ramping Terrain (`TerrainHeightGenerator.cs`, all 6 `Terrain_*_Default.asset`):**
  - Boosted base wave & set-piece budgets (`maxSlopeTan * 0.80`, `maxCurvature * 0.54`, `featureAmp 1.36 + 0.52*d01`) and sharpened every Hill Climb Racing section: steeper `0.44` mountain peaks (`1.45×`) with narrow summits, choppier 4-hump `8π` washboard whoops (`1.15×`), sharper `0.32` jump kickers + deeper landing dips, deeper `-1.38` high-speed canyon plunges, sharper twin crests, and rarer `1-in-7` recovery breathers (`22–26 m` every `350–380 m`).
  - Compressed `maxDifficultyDistanceMeters` to **`600–720 m`** (`Cave 600`, `Moon 620`, `Desert 640`, `Countryside/Arctic 660`, `Highway 720`) with steeper initial (`22–30°`) and advanced (`46–54°`) slopes — observed Countryside peaks reach **`43.51°`** while preserving EditMode test bounds (`TEST_CFG maxSlope 33.13° <= 42°`, `maxCurv 0.277 <= 0.33`).
- **Tighter Petrol Checkpoint Tension (`CollectibleSpawn_Default.asset`, all 10 `Vehicle_*.asset`):**
  - Stretched progressive petrol checkpoints to **`130 m` start**, **`135–185 m` spacing** (`~132 m → 266 m → 410 m → 557 m → 715 m → +185 m`).
  - Tightened all 10 vehicle tanks to **`21–32 s` full-throttle** (`RaceCar 21 s`, `DirtBike 22 s`, `Jeep 24 s`, `MonsterTruck/RallyCar/Snowmobile 25 s`, `HeavyTruck 27 s`, `Tractor/Bus 29 s`, `ElectricBuggy 32 s`) for genuine late-run `LOW FUEL!` pressure unless players maintain momentum and upgrade.
- **Tougher Stock Climbing & Slipperier Biome Surfaces (`VehicleController.cs`, all 7 `.physicsMaterial2D` assets):**
  - Lowered stock Lv1 grounded traction assist (`0.24 → 0.185`, clamp `1.0..9.8`) while raising upgrade torque scaling (`Mathf.Lerp(1f, torqueRatio, 0.78f)`) so steep climbs demand throttle control, momentum, and Garage `Engine`/`Tires` upgrades.
  - Tuned distinct biome traction across all 7 physics materials (`PM_Ground_Arctic: 0.48`, `Desert: 0.68`, `Moon: 0.72`, `Cave: 0.78`, `Highway: 0.96`, `Default: 1.08`, `PM_Tire_Default: 1.45`).

---

## [Progressive Petrol Distance & Varied Hill Climb Racing Terrain Sections (`BUG-021`)] — 2026-12-05

### Upgraded & Fixed
- **Authentic Hill Climb Racing Petrol Distance & Tank Duration (`CollectibleSpawner.cs`, `CollectibleSpawn_Default.asset`, all 10 `Vehicle_*.asset`):**
  - Replaced static `65–105 m` petrol spacing with progressive deterministic checkpoints (`115 m → 230 m → 352 m → 480 m → 615 m → +155 m` cap) placed on flatter reachable crests/plateaus (`maxFuelPlacementSlopeDegrees: 22°`).
  - Balanced all 10 vehicle fuel capacities & drain rates to realistic Hill Climb Racing `29–46 s` full-throttle tanks (`~255–330 m` brisk reach, `~190–250 m` relaxed-driving reach) so players driving simply and steadily always reach petrol cans comfortably while keeping deep runs engaging.
- **Distinct Sculpted Hill Climb Racing Road Sections (`TerrainHeightGenerator.cs`, all 6 `Terrain_*_Default.asset`):**
  - Expanded section spans (`macroSegmentLength: 46–54 m`, `blendWidth: 9–11 m`) and replaced uniform sine-wave scaling with 6 distinct, C²-blended sculpted Hill Climb Racing terrain archetypes: **Starter Rollers**, **Stunt Jump Kicker + Catch Basin**, **Rhythm Washboard Whoops**, **Steep Mountain Climb + Rewarding Summit Plateau**, **Fast Rollercoaster Canyon Valley**, **Twin Rally Crests**, and periodic calm **Recovery Breathers**.
  - Added a curated opening variety tour (`0–288 m`) and zero back-to-back duplicate section selection so the road constantly changes into exciting harder climbs & jumps while remaining mathematically smooth and drivable (`maxSlope 37.6°`, `maxCurv 0.176`).
- **Automated Regression Tests (`TerrainHeightGeneratorTests.cs`, `GameplayAndCollectiblesTests.cs`):** Added section variety & non-repetition verification and progressive petrol spacing checks (**107 EditMode + 21 PlayMode = 128 tests**).

---

## [Dirt Bike Visual Overhaul & Gravity / Anti-Spin Physics Fix (`BUG-020`)] — 2026-12-05

### Fixed & Upgraded
- **Global Spin-in-Place & Gravity Stability Fix (`AirRotationController.cs`, `VehicleController.cs`, all 10 `Vehicle_*.asset`):**
  - Removed artificial 2-wheel grounded air-rotation torque that overpowered gravity on light RWD vehicles (`DirtBike`) and low-gravity `Moon` (`-2.4 m/s²`).
  - Gated 1-wheel nose-up assist strictly to moving forward (`speed > 3.2 m/s`) below `28°` tilt while keeping Brake nose-down recovery active and adding anti-loop wheelie damping past `48°`.
  - Scaled mid-air flip torque cleanly by stage gravity (`sqrt(|g| / 9.81)`) and chassis inertia (`inertia / 1.85`), added a low-speed airborne spin guard and smooth pedal-release rotational damping so vehicles flip smoothly in mid-air without spinning round-and-round on one spot.
  - Hardened `VehicleController.ApplyGroundedTractionDriveAssist` with upright pitch tapering (`up.y` `0.55–0.85`), clamped upward drive vector (`driveDir.y <= 0.48`), and stage gravity scaling so steep wheelies push forward along hills rather than launching straight upward off the rear tire.
  - Rebalanced all 10 `Vehicle_*.asset` configs (`DirtBike` mass `1.85`, CoM `{0.14, -0.22}`, motor torque `130`, `airRotationTorque 28`, `chassisAngularDamping 0.24`, wheel radius `0.42`; normalized `AirPerMass` to `5.8–10.7` across the entire roster).
- **Complete Kawasaki-Green Dirt Bike Overhaul (`SPR_VEH_DirtBike_Body.png`, `Vehicle_DirtBike.prefab`, `Vehicle_DirtBike_Config.asset`):**
  - Replaced the hollow orange dirt bike body with a complete, full-engine lime-green & white motocross chassis (matching `SPR_VEH_DirtBike_Preview.png`) featuring detailed cylinder cooling fins, crankcase, exhaust header & muffler, black rear coil monoshock, gold USD front forks, and brushed silver rear swingarm with zero interior white gaps.
  - Aligned front/rear wheels dead-center onto the fork & swingarm axle hubs (`+0.99,-0.42` / `-0.92,-0.42`, radius `0.42`, scale `0.35`, `SortingOrder 1` behind forks/swingarm), disabled redundant vertical Jeep coil-shock sprites, moved exhaust puffs to the muffler tip (`-1.02, 0.24`), and seated the rider cleanly on the motocross saddle with zero neck gap.

---

## [Pause Menu Redesign & Dedicated Zero-Pinch Audio Sliders (`BUG-019`)] — 2026-12-05

### Added
- **Dedicated Slider UI Sprites:** Added [SPR_UI_Slider_Track.png](Assets/_Game/Art/UI/HUD/SPR_UI_Slider_Track.png) (`256×28`, horizontal 3-slice `16,0,16,0`), [SPR_UI_Slider_Fill.png](Assets/_Game/Art/UI/HUD/SPR_UI_Slider_Fill.png) (`256×20`, horizontal 3-slice `12,0,12,0`), and circular 3D chrome-and-sky-blue [SPR_UI_Slider_Knob.png](Assets/_Game/Art/UI/HUD/SPR_UI_Slider_Knob.png) (`128×128`) with deterministic `.meta` GUIDs so audio sliders never pinch into pointed tips or show fuel-bar notches.

### Fixed
- **Pause Menu Layout & Audio Drawer (`PauseMenuController.cs`, `GameplayHUD.cs`, `Gameplay.unity`, `GameplayHUD.prefab`):**
  - Added a sleek `PAUSED` header ribbon with cyan divider line, optically centered `+5 px` button labels on `RESUME`/`RESTART`/`AUDIO`/`MAIN MENU`, and dynamic compact (`508 px`) ↔ expanded (`674 px`) sizing (`AUDIO` ↔ `HIDE AUDIO`).
  - Replaced the unlabeled, pinched side-by-side sliders with a dark inset Audio Tray featuring stacked, clearly labeled **`MUSIC`** (cyan) and **`SFX`** (emerald) sliders with round chrome knobs and live percentage readouts (`0%–100%`).
  - Hid active driving HUD, pedals, and bottom chrome speedometer dials while Paused (automatically restored on Resume) so gauges no longer poke out underneath the Pause card.
- **Main Menu Settings Sliders (`SettingsUI.cs`, `MainMenu.unity`):** Wired the new zero-pinch slider track, glossy fill, and circular chrome knob onto `MusicSlider` and `SfxSlider` in `MainMenu.unity` and matched clean inset fill & knob layout in `SettingsUI.cs`.

---

## [Vibrant Arcade UI Overhaul, 3D Sport Pedals & Cave Horizon Fix (`BUG-018`)] — 2026-12-05

### Upgraded & Fixed
- **Glossy Vibrant HUD Panels, Bars, Icons & 3D Buttons (`SPR_UI_Panel_Card`, `SPR_UI_FuelBar_Frame/Fill`, `SPR_UI_Button_Primary/Secondary/Danger`, `SPR_UI_Icon_Fuel/Coin/Pause`, `FuelBarUI.cs`, `Gameplay.unity`):**
  - Fixed 9-slice border pinching on `FuelFrame` (`border 24×14`, height `52 px`) and `Panel_Card` (`border 28`, `CoinCounter` `296×68`, `DistanceDisplay` `356×106`), upgrading every HUD pill, menu card, and dialog to a vibrant sapphire-and-silver glossy bevel with bright top gloss.
  - Upgraded the Fuel gauge with a brushed chrome bezel, luminous candy-gloss segmented energy fill (`#33F55C` green → `#FFD624` amber → `#FF3838` crimson), and a chunky illustrated red/gold racing jerrycan icon; upgraded the Coin icon to an embossed gleaming star coin and `PauseButton` to a 3D sky-to-royal-blue candy-gloss arcade button.
  - Added generous top/bottom text padding inside `DistanceDisplayWidget` so `0 m` and `BEST 329 m` never touch the card borders.
- **Forged 3D Racing Sport Pedals (`SPR_UI_Pedal_Brake_Normal/Pressed.png`, `SPR_UI_Pedal_Gas_Normal/Pressed.png`, `Gameplay.unity`):** Replaced flat pale grey pedals with brushed-titanium 3D billet racing pedals featuring anodized red/green rims, 4 machined corner hex rivets, vulcanized rubber grip ribs, illuminated glossy `BRAKE`/`GAS` nameplates, and glowing active pressed states (`Brake` `248×212`, `Gas` `212×265`).
- **Clean Floating Chrome Gauges & Glossy `KM/H` Badge (`VehicleDashboardGaugesUI.cs`, `Gameplay.unity`):** Removed the near-black `SpeedPill` tint override and sharp rectangular `DashboardPodBridge`, lifting the chrome `RPM`/`SPEED` dials (`y = 134`) with a full-brightness `168×56` glossy sapphire-and-cyan `KM/H` badge cleanly above the bottom edge and synced scene needle pivots to `(0.5, 0.5)`.
- **Cave Horizon Line Removal (`SPR_ENV_Cave_Distant.png`):** Replaced the top-edge hanging stalactites that created a hard horizontal cutoff line across the Cave sky with organic rising subterranean cavern ridges and bioluminescent twin crystal clusters against a fully transparent upper edge.

---

## [Biome Backgrounds, Speedometer Cluster, Coin Ribbons & Game Over Polish (`BUG-017`)] — 2026-12-05

### Upgraded & Fixed
- **All 6 Map Backgrounds & 14 Illustrated Cartoon Biome Props:** Replaced flat single-color hills and primitive polygon rocks across `Countryside`, `Desert`, `Arctic`, `Moon`, `Highway`, and `Cave` with `24` mathematically seamless illustrated skies & parallax layers (Alpine snow peaks & fences, Monument Valley red canyon mesas & dunes, Aurora Borealis & glaciers, starry Earthrise & lunar craters, golden-hour coastal city skyline & suspension bridge, bioluminescent stalactite crystal cavern) plus `14` crisp hand-illustrated cartoon props (saguaro cactus, layered canyon rock, snow pine, ice shard, crater rock, lunar radar beacon, highway lamp, interstate sign, amethyst crystals, stalagmite, oak trees, wildflower bushes), calibrated to matching world scale (`PPU 200` on `512×512` props) preserving all `.meta` GUIDs.
- **High-Res Racing Speedometer & Tachometer Cluster (`VehicleDashboardGaugesUI.cs`, `SPR_UI_Gauge_RPM/Boost/Needle.png`, `Gameplay.unity`):** Replaced low-res `256×256` dials and off-center needle with `512×512` high-contrast luxury racing `RPM` & `SPEED (0–100 KM/H)` dials, dead-center-pivot `(0.5, 0.5)` racing needle synced directly to true live `KM/H`, integrated dark dashboard bridge pod, and elevated glowing cyan digital `KM/H` readout.
- **Terrain-Aware Rhythmic Coin Arrangements (`CollectibleSpawner.cs`, `CollectibleSpawn_Default.asset`, `CoinCollectible.cs`):** Replaced mixed random denominations & valley-floating arcs with smooth, uniform road-hugging ribbons (`5–7` coins, `1.45 u` spacing, `0.95 m` height) plus curvature-detected convex hill-crest Jump Arcs (`2.0 m` peak) crowned by a single higher-tier apex coin and balanced visual scaling (`1.00–1.08×`).
- **Game Over Presentation Polish (`GameOverUI.cs`, `Gameplay.unity`):** Reparented stat values directly inside each row with explicit `HorizontalAlignmentOptions.Right`, added a crimson/gold header band, replaced the squished `NEW BEST DISTANCE!` pill with a crisp emerald-gold banner, added a masking-tape Polaroid pin and bottom-right `CRASH CAM` stamp, and optically centered text inside the 3D glossy `RETRY`/`GARAGE`/`MENU` buttons.

---

## [Crash Camera Zoom, Polaroid Snapshot & Side-by-Side Game Over Redesign (`BUG-016`)] — 2026-12-05

### Added
- **Dramatic 1.45 s Crash Camera Zoom & Live World Snapshot (`GameplayCameraController.cs`, `GameplayController.cs`):** Smoothly zooms the orthographic camera directly onto the crashed vehicle & driver (`BeginCrashFocus`, `orthoSize = 3.15`) over `1.45 s`, then captures a clean world-only `560×376` `Texture2D` snapshot (`CaptureCrashSnapshotTexture`, excluding HUD overlays) with a crisp white Polaroid shutter flash and click SFX.

### Fixed
- **Side-by-Side Polaroid + Right-Side Results Screen (`GameOverUI.cs`, `GameplayHUD.cs`, `TouchVehicleInput.cs`, `VehicleInputRouter.cs`, `Gameplay.unity`):**
  - Displays the live zoomed crash photo inside a tilted Polaroid `"CRASH CAM"` frame with stage/vehicle/distance caption on the **left** side and a redesigned, cleanly padded Results Card on the **right** side.
  - Fixed `NEW BEST DISTANCE!` badge overflow (`420×44` auto-fitted pill), added explicit labels (`DISTANCE`, `BEST DISTANCE`, `COINS COLLECTED`, `STUNT & BONUS`, gold `TOTAL EARNED` bar) on sleek dark strips safely inside the 9-slice metallic card bevel, and aligned `RETRY` / `GARAGE` / `MENU` buttons cleanly.
  - Automatically hides active driving HUD (`FuelBar`, `DistanceDisplay`, `CoinCounter`, `PauseButton`, chrome `RPM`/`BOOST` gauges, and `Brake`/`Gas` pedals) during crash zoom and Game Over, restoring them cleanly on Retry.

---

## [Master Prompt Audit, `OutOfFuel` Recovery, Editor Automation & `Docs/` Suite] — 2026-12-05

### Added
- `Assets/_Game/Editor/HillRacingEditorTools.cs`: Four safe, idempotent Unity Editor commands (`Tools → Hill Racing → Setup Gameplay`, `Validate Project`, `Create Vehicle`, `Create Stage`) with non-destructive asset generation and prefab missing-script validation.
- Synchronized 15-file `Docs/` documentation suite (`GAMEPLAY_ARCHITECTURE.md`, `PROJECT_AUDIT.md`, `IMPLEMENTATION_PLAN.md`, `VEHICLE_PHYSICS.md`, `TERRAIN_GENERATION.md`, `CAMERA_SYSTEM.md`, `INPUT_SYSTEM.md`, `GAMEPLAY_UI.md`, `FUEL_AND_COINS.md`, `SAVE_SYSTEM.md`, `DEPENDENCIES.md`, `TESTING_CHECKLIST.md`, `PERFORMANCE_REPORT.md`, `KNOWN_ISSUES.md`, `IMPLEMENTATION_STATUS.md`).
- Automated tests for `OutOfFuel` coasting recovery, full state lifecycle (`Loading`, `OutOfFuel`, `Results`), and `VehicleController` engine fuel cutoff (+2 EditMode tests, +1 PlayMode test; **106 EditMode + 21 PlayMode = 127 tests total**).

### Changed
- **True `OutOfFuel` Engine Cutoff & Coasting Recovery:** Extended `GameplayRunState.cs` (`Loading`, `OutOfFuel`, `Results`) and `GameplayStateMachine.cs` (`IsRunActive`, `Playing ↔ OutOfFuel`, `GameOver → Results`), added `VehicleController.SetEngineFuelAvailable(bool)` so zero fuel cuts engine throttle while preserving natural downhill momentum & braking, and updated `GameplayController.cs` + `GameplayHUD.cs` so coasting into a Fuel Can recovers cleanly back into `Playing`.
- **Mobile Background Auto-Pause & Audio/VFX Polish:** Added `OnApplicationPause` / `OnApplicationFocus` input clearing and auto-pause to `GameplayController.cs`; updated `EngineAudioController.cs` to scale against upgraded `RuntimeStats.MaxForwardSpeed`, fade cleanly when fuel-stalled, and play cooldown-gated `SoundEffectId.TireSkid` during hard grounded braking; suppressed combustion exhaust puffs when out of fuel in `VehicleEffectsController.cs`; added `ToggleMusicMute()` / `ToggleSoundMute()` helpers to `PauseMenuController.cs`.

---

## [Speed Rebalance & Loading Screen Vehicle Alignment Fix (`BUG-014`)] — 2026-12-05

### Fixed
- **Controllable Speed & Smooth Upgrade Curve:** Rebalanced all 10 `Vehicle_*.asset` configs (`Tractor 9.2 m/s / 33→54 km/h`, `Bus 10.2 / 37→60`, `Hill Jeep 10.5 / 38→61`, `Heavy Truck 11.0 / 40→64`, `Monster Truck 11.5 / 41→67`, `Dirt Bike 12.2 / 44→71`, `Snowmobile 12.5 / 45→73`, `Rally Car 13.5 / 49→79`, `Electric Buggy 13.8 / 50→81`, `Race Car 14.8 / 53→86 km/h`) while preserving `1.15–1.17x` motor-speed headroom (zero motor choke); tuned `UpgradeConfig_Default.asset` (`1.62x` max speed, `1.75x` torque, `1.72x` motor speed, `1.40x` grip, `1.35x` accel) and softened `VehicleController.ApplyGroundedTractionDriveAssist` (`0.24x`, clamped `1.5..11.5 m/s²`) for crisp hill climbing and crest jumps without excessive speed.
- **Loading Screen Car, Driver & Logo Polish (`Bootstrap.unity`, `LoadingVehicleAnimator.cs`):** Fixed `VehiclePresentation` draw order and exact alignment (moved `RearSuspension` & `FrontSuspension` cleanly behind `VehicleBody` so shocks no longer poke through wheel spokes, seated `DriverBody` snugly in the cab behind the door, placed `DriverHead` seamlessly onto the collar in front of the rollbar matching `Vehicle_Jeep.prefab`, and centered both wheels inside their wheel arches); unified `LoadingVehicleAnimator.cs` torso/head bounce motion so the driver's head never separates during bounce animation; adjusted `StartupCanvas` (`m_MatchWidthOrHeight: 0.85`) and `GameLogo` (`y: -36`, `620x232`) so the checkered flags have clean top clearance on wide `20:9` phones.

---

## [Unlockable Stages/Roads & All 9 Unlockable Vehicles Fix (`BUG-013`)] — 2026-12-05

### Fixed
- **Unique Biome Roads & Environments:** Rewired `Terrain_Desert_Default.asset`, `Terrain_Arctic_Default.asset`, `Terrain_Moon_Default.asset`, `Terrain_Highway_Default.asset`, and `Terrain_Cave_Default.asset` from Countryside materials to their own `MAT_*_Soil.mat` and `MAT_*_Cap.mat` biome materials, and upgraded all 5 biome road textures (`TEX_TER_*_Soil/Cap.png`) to crisp, seamless illustrated strata & surface caps.
- **Moon & Cave Environment Initialization:** Allowed `cloudCount >= 0` in `EnvironmentConfig.cs` (`Validate` / `OnValidate`) and added clean zero-cloud handling in `CloudController.cs` so `Environment_Moon` and `Environment_Cave` initialize without aborting; hardened environment prefab activation in `GameplayTerrainBootstrap.cs` and added stage-material & environment validation to `Phase6To15Validators.cs` (+1 EditMode test in `ParallaxAndEnvironmentTests.cs`, **104 EditMode + 20 PlayMode = 124 tests**).
- **All 9 Unlockable Vehicles Overhaul:** Replaced primitive placeholder bodies & wheels on `DirtBike`, `MonsterTruck`, `Tractor`, `RaceCar`, `Bus`, `RallyCar`, `HeavyTruck`, `Snowmobile`, and `ElectricBuggy` with original AAA 2D cartoon chassis art (`SPR_VEH_*_Body.png`) and custom treaded wheels (`SPR_VEH_*_Wheel.png`); calibrated wheel visual scales (`radius / 1.20`), level wheel-bottom anchor offsets (fixing unequal-wheel tilt on `Tractor`, `RaceCar`, `Snowmobile`), suspension/damping/grace settings, and driver cab/saddle seating across all 9 prefabs & configs; updated `VehicleSelectionCardUI.cs` to display `KM/H`.

---

## [Real-Device Gameplay Physics, Progression & Coin Tier Tuning (`BUG-012`)] — 2026-12-05

### Added
- 3 new embossed collectible coin sprites with deterministic `.meta` GUIDs: `SPR_COL_Coin_10.png` (Silver-Sky), `SPR_COL_Coin_15.png` (Emerald-Mint), and `SPR_COL_Coin_50.png` (Royal Gold), paired with refreshed `SPR_COL_Coin_5.png` (Copper-Bronze) and `SPR_COL_Coin_100.png` (Ruby-Gold Mega Coin).
- `StuntController.MidAirFlipCompleted` live mid-air flip feedback event and `GameplayController.DifficultyZoneEntered` progression banner (`MEDIUM TERRAIN!` / `HARD TERRAIN!`).
- Additional EditMode unit test coverage in `EconomyAndUpgradeTests.cs`, `GameplayAndCollectiblesTests.cs`, and `DriverStuntCrashTests.cs` (`103` EditMode + `20` PlayMode = `123` tests total).

### Changed
- **Speed & Upgrade Effectiveness Fix:** Removed the `maxMotorSpeed` bottleneck across all 10 `Vehicle_*.asset` configs and guaranteed motor-speed headroom inside `VehicleRuntimeStats.Build`; increased `UpgradeConfig_Default.asset` Engine scaling (`2.20x` torque, `1.85x` speed, `1.95x` motor speed, `+40%` accel, `350` base cost, AWD unlock at Drivetrain Lv 3, Hill Jeep 4x4); added physically scaled grounded forward drive assist in `VehicleController.cs` + upgraded tire/ground friction (`PM_Tire_Default`: `1.65`, `PM_Ground_Default`: `1.35`); synced `VehicleDashboardGaugesUI.cs` and `GarageUI.cs` (`KM/H`) directly to upgraded `VehicleRuntimeStats`.
- **Jumping, Air Rotation & Stunt Coin Rewards:** Tuned springier suspension damping (`0.44–0.54`), reduced `groundedGracePeriod` (`0.08s → 0.03s`) and `chassisAngularDamping` (`0.15 → 0.06`), increased mid-air flip torque (`34–62 N·m`), angular velocity ceiling (`360–500 deg/s`), and responsiveness (`14–20`), added 1-wheel crest takeoff/wheelie pitch assist in `AirRotationController.cs`, tuned `GameplayController` stunt thresholds (`0.65s` airtime, `300°` flip), and upgraded `StuntToastUI.cs` to stack same-frame flip + airtime coin payouts (`+1000 BACK/FRONT FLIP!` + `+250+ AIR TIME!`).
- **Progressive Easy → Medium → Hard Terrain:** Rebalanced `TerrainHeightGenerator.cs` and all 6 `Terrain_*_Default.asset` configs (`maxDifficultyDistanceMeters: 850–950 m`) into unmistakable **Easy (`0–150 m`) → Medium (`150–420 m`) → Hard (`420–900 m+`)** zones with redesigned asymmetric launch kickers & catch valleys (`JumpOpportunity`) starting with a fun starter jump right in the opening 60 m.
- **Varied `5, 10, 15, 50, 100` Coin System:** Updated `CollectibleSpawnConfig.cs`, `CollectibleSpawn_Default.asset`, `CollectibleSpawner.cs`, and `CoinCollectible.cs` to spawn mixed escalating `5 / 10 / 15 / 50 / 100` denominations with apex/jump-arc tier boosts and larger visual scaling on `50` and `100` mega coins.

---

## [Premium Visual, UI/UX, Vehicle/Driver & Loading Screen Overhaul (`BUG-011`)] — 2026-12-05

### Added
- `Assets/_Game/Editor/StartupScenePlayModeHook.cs`: Configures `EditorSceneManager.playModeStartScene` to `Bootstrap.unity` by default (with `Tools → Hill Racing → Start Play Mode From Bootstrap` toggle & `Open Bootstrap Scene` shortcut) so pressing Play always runs Splash → Animated Loading Screen → Main Menu.
- `Assets/_Game/Scripts/UI/Gameplay/VehicleDashboardGaugesUI.cs`: Live bottom-center chrome analog `RPM` & `BOOST/SPEED` dials with spring-damped needles and `KM/H` digital readout in `Gameplay.unity`.
- 10 complete assembled vehicle showcase preview sprites (`SPR_VEH_*_Preview.png` with full wheels & ground shadows), `SPR_UI_MenuBackdrop_Hero.png`, `SPR_UI_Gauge_RPM.png`, `SPR_UI_Gauge_Boost.png`, `SPR_UI_Gauge_Needle.png`, `SPR_UI_Icon_Vehicles.png`, and `SPR_UI_Icon_Stages.png`.

### Changed
- **Hero Jeep, Expressive Driver & Loading Vehicle:** Upgraded `SPR_VEH_Jeep_Body.png`, `FrontWheel/RearWheel.png`, `Suspension.png`, `SPR_CHAR_Driver_Body/Head.png` (and matching `Loading` sprites) with original bold-outlined 2D cartoon illustrations, seated `DriverBody` behind the Jeep door layer in `Vehicle_Jeep.prefab`, and wired all 10 `Vehicle_*_Config.asset` files to their full assembled preview sprites.
- **Main Menu & Race Loading Overhaul (`MainMenu.unity`, `MainMenuController.cs`, UI Prefabs):** Enabled true 9-slice (`spriteBorder` + `m_Type: 1`) on all UI cards/buttons/frames (eliminating stretched glare), centered embossed 3D `HILL CLIMB RACE` logo over the sunlit illustrated hero backdrop, added clickable Vehicle & Stage showcase cards, icon-equipped bottom nav dock, pulsing `START RACE` button, and a full scenic `1.15 s` Race Loading Screen with stage backdrop, bouncing vehicle preview, and rotating tips.
- **Bootstrap & Environments (`Bootstrap.unity`, `LoadingScreenConfig.asset`, 6 Biomes, Collectibles):** Tuned startup loading duration (`1.75 s`) and wired startup audio clips; upgraded all 6 scenic biome preview postcards, seamless layered Countryside soil tile, lush tufted grass strip, 3D embossed coins (`5/25/100/500`), and chunky red metal fuel jerrycan.

---

## [Post-Phase 15 Live Gameplay Polish (`BUG-008`..`BUG-010`)] — 2026-12-04

### Added
- `Assets/_Game/Scripts/Input/InputSystemUIAutoBinder.cs`: Automatic `SubsystemRegistration` + `AfterSceneLoad` + `sceneLoaded` safeguard ensuring every active `InputSystemUIInputModule` has valid, enabled default UI input actions across all scenes (safe with Domain Reload disabled).

### Changed
- **Bold Hill Climb Racing Terrain (`BUG-009`, `BUG-010`):** Updated `TerrainHeightGenerator.cs`, `TerrainDifficultyController.cs`, and all 6 `Terrain_*_Default.asset` configs so unmistakable rolling hills start right after the `4.5 m` launch pad (`+2.6 m` starter hill -> `-3.3 m` valley -> `+3.7 m` climb within the first `100 m`, growing smoothly up to `16 m+` amplitude with `groundDepth: 30`), fixed segment-center difficulty selection eliminating curvature step spikes, and kept opening `< 45 m` coins `HillFollowing` in `CollectibleSpawner.cs`.
- **Tactile Mechanical Gas & Brake Pedals (`BUG-009`, `BUG-010`):** Upgraded `PedalButton.cs`, `TouchVehicleInput.cs`, `VehicleInputRouter.cs`, `Gameplay.unity`, `VehicleControls.prefab`, and `SPR_UI_Pedal_*` sprites with smooth `-18 px` downward push + `0.78` hinge-squash + depressed lit-badge sprites, `releaseOnPointerExit = false`, and live keyboard (`D`/`A`/Arrow keys) + touch/mouse visual sync.
- **HUD & Environment Cleanup (`BUG-008`, `BUG-009`):** Disabled overlapping legacy dev telemetry panels by default in `Gameplay.unity`, grounded background vegetation (`vegetationBaseY = -3.2`), gated first-run `NEW RECORD!` to `>= 50 m`, and upgraded HUD/button sprites.

---

## [Phases 6–15 — Complete Integrated Game Delivery] — 2026-12-04

### Added
- **Phase 6 (Core Gameplay, Coins, Fuel & Distance):** `GameplayRunState.cs`, `GameplayStateMachine.cs`, `RunStatistics.cs`, `DistanceTracker.cs`, `FuelController.cs`, `GameplayController.cs`, `CollectibleSpawnConfig.cs`, `CollectibleBase.cs`, `CoinCollectible.cs`, `FuelCollectible.cs`, `CollectiblePool.cs`, `CollectibleSpawner.cs`, `CollectibleSpawn_Default.asset`, `CoinCollectible.prefab`, `FuelCollectible.prefab`, and 5 original collectible PNG sprites.
- **Phase 7 (Driver Physics, Stunts, Crash & Game Over):** `DriverController.cs` (second-order spring-damped lean/bobbing + ground-overlap head impact sensor), `StuntController.cs` (unwrapped `Mathf.DeltaAngle` front/back flip & airtime tracker), `CrashDetector.cs`, `GameOverController.cs`.
- **Phase 8 (Complete Gameplay HUD & Modals):** `UIAnimatorUtility.cs`, `FuelBarUI.cs`, `CoinCounterUI.cs`, `DistanceDisplayUI.cs`, `StuntToastUI.cs`, `PauseMenuController.cs`, `GameOverUI.cs`, `GameplayHUD.cs`, 19 HUD icons/buttons/panels, `GameplayHUD.prefab`, `PauseMenu.prefab`, `GameOverPanel.prefab`.
- **Phase 9 (Main Menu, Vehicle/Stage Selection, Garage & Settings):** `MainMenuController.cs`, `VehicleSelectionUI.cs`, `VehicleSelectionCardUI.cs`, `StageSelectionUI.cs`, `StageSelectionCardUI.cs`, `GarageUI.cs`, `UpgradeUI.cs`, `UpgradeCardUI.cs`, `SettingsUI.cs`, `AppSessionState.cs`, `VehicleSelectionCard.prefab`, `StageSelectionCard.prefab`, `UpgradeCard.prefab`, and full responsive `MainMenu.unity` UI hierarchy.
- **Phase 10 (10-Vehicle Roster & Upgrade System):** `UpgradeConfig.cs`, `VehicleRuntimeStats.cs`, `UpgradeManager.cs`, `UpgradeConfig_Default.asset`, 9 additional original vehicles (`DirtBike`, `MonsterTruck`, `Tractor`, `RaceCar`, `Bus`, `RallyCar`, `HeavyTruck`, `Snowmobile`, `ElectricBuggy`) with 18 PNG sprites, 9 `VehicleConfig` assets, and 9 reusable prefabs.
- **Phase 11 (6-Stage Biome Roster):** `StageConfig.cs`, `ContentCatalog.cs`, `ContentCatalog.asset`, 5 additional biomes (`Desert`, `Arctic`, `Moon` low-gravity `-2.4`, `Highway`, `Cave`) with 46 biome PNGs/previews, 10 URP terrain materials, 5 `PhysicsMaterial2D` assets, 5 `Environment_*.prefab`, 5 `Terrain_*.asset`, 5 `Environment_*.asset`, and 6 `Stage_*.asset`.
- **Phase 12 (Economy & Versioned Atomic Save System):** `EconomyConfig.cs`, `EconomyConfig_Default.asset`, `RewardCalculator.cs`, `EconomyManager.cs`, `VehicleUnlockService.cs`, `StageUnlockService.cs`, `PlayerSaveData.cs`, `SaveValidator.cs`, `SaveMigrationService.cs`, `SaveManager.cs`.
- **Phase 13 (Audio & Pooled Visual Effects):** 21 original procedural 16-bit PCM WAV files (`4` music loops, `2` engine loops, `11` gameplay SFX, `4` UI SFX), `AudioConfig.cs`, `AudioConfig_Default.asset`, `AudioManager.cs`, `SoundEffectPlayer.cs`, `EngineAudioController.cs`, 7 VFX PNG sprites, 5 effect prefabs, `ParticlePool.cs`, `VehicleEffectsController.cs`, `QualityConfig.cs`, `QualityConfig_Default.asset`, `QualitySettingsController.cs`.
- **Phases 14–15 (Testing, Validators, Branding & Build Automation):** `Phase6To15Validators.cs`, `BuildAutomation.cs`, 5 new EditMode test fixtures (+17 tests; **102 EditMode total**), 2 new PlayMode test fixtures (+3 tests; **20 PlayMode total** — **122 automated tests total**), `SPR_UI_AppIcon.png`, `SPR_UI_FeatureGraphic.png`, and full Phase 6–15 + Final Implementation documentation suite (`REFERENCE_GAME_ANALYSIS.md`, `PROGRESS.md`, `GAMEPLAY_SYSTEM.md`, `COLLECTIBLE_SYSTEM.md`, `FUEL_SYSTEM.md`, `STUNT_SYSTEM.md`, `UPGRADE_SYSTEM.md`, `AUDIO_SYSTEM.md`, `ASSET_LICENSES.md`, `BUG_TRACKER.md`, `PERFORMANCE_REPORT.md`, `BUILD_GUIDE.md`, `ANDROID_RELEASE_GUIDE.md`, `KNOWN_LIMITATIONS.md`, `PHASE_06_REPORT.md`..`PHASE_15_REPORT.md`, `FINAL_IMPLEMENTATION_REPORT.md`).

### Changed
- `Assets/_Game/Scenes/Bootstrap.unity`, `MainMenu.unity`, `Gameplay.unity` (all GUIDs preserved): Wired `ContentCatalog` into `AppBootstrapper`, built complete `MainMenu.unity` UI, integrated `GameplaySystems` & `GameplayHUDRoot` into `Gameplay.unity`.
- `ProjectSettings/ProjectSettings.asset`: Configured original Company Name (`Apex Trail Studios`), Application Identifier (`com.apextrail.hillclimbrace`), and Version (`1.0.0`).
- Extended `AppBootstrapper.cs`, `AppServices.cs`, `VehicleConfig.cs`, `VehicleController.cs`, `VehicleSuspension.cs`, `WheelMotorController.cs`, `AirRotationController.cs`, `VehicleSpawner.cs`, `TerrainGenerator.cs`, and `GameplayTerrainBootstrap.cs` with backwards-compatible progression, stage switching, upgrade stat application, and run lifecycle hooks.

---

## [Phase 5 — Advanced Camera System, Multilayer Parallax Background & Environment Design] — 2026-12-04

### Added
- **Original Countryside Environment Artwork (16 PNG Sprites + Sprite `.meta` files, 100 PPU, ASTC 6×6 mobile overrides):**
  - Sky (`Assets/_Game/Art/Environments/Countryside/Sky/`): `SPR_ENV_Countryside_SkyGradient.png` (`1024×1024`)
  - Clouds (`Clouds/`): `SPR_ENV_Countryside_Cloud_01..04.png` (`512×256`, 4 soft puffy variants)
  - Mountains & Hills (`Mountains/`, `Hills/`): `SPR_ENV_Countryside_DistantMountains.png`, `FarHills.png`, `NearHills.png` (`2048×1024` seamless Repeat U / Clamp V)
  - Trees, Bushes & Decorations (`Trees/`, `Bushes/`, `Decorations/`): `Tree_Large` (`512×768`), `Tree_Medium` (`512×512`), `Tree_Small` (`256×512`), `Bush_01..02` (`256×256`), `GrassCluster` (`256×128`), `Flowers` (`128×128`), `Stone` (`128×128`) — all bottom-center pivot `(0.5, 0.0)`
- **Configuration & 16 New Runtime Scripts (`Assets/_Game/Scripts/`):**
  - Configuration: `Configuration/CameraConfig.cs` (`Assets/_Game/ScriptableObjects/Cameras/Camera_Countryside_Default.asset`) and `Configuration/EnvironmentConfig.cs` (`Assets/_Game/ScriptableObjects/Environments/Environment_Countryside_Default.asset`)
  - Camera (Option A — Custom Lightweight Orthographic Camera): `Camera/CameraTargetProvider.cs`, `CameraLookAhead.cs`, `CameraZoomController.cs`, `TerrainAwareCamera.cs`, `GameplayCameraController.cs`
  - Environment & Parallax: `Environment/Parallax/ParallaxLayer.cs`, `BackgroundTileRepeater.cs`, `ParallaxController.cs`, `Environment/Clouds/CloudController.cs`, `Environment/Vegetation/VegetationController.cs`, `Environment/Decorations/EnvironmentObjectPool.cs`, `TerrainDecorationSpawner.cs`, `Environment/EnvironmentController.cs`
  - Debug Overlay: `UI/Controls/CameraEnvironmentDebugOverlay.cs`
- **Prefabs:**
  - `Assets/_Game/Prefabs/Cameras/GameplayCamera.prefab`
  - `Assets/_Game/Prefabs/Environments/Environment_Countryside.prefab` (8 GameObjects, 0 colliders, layered strictly behind Opaque `SoilMesh` at `Z = 0.2`)
- **Editor Tooling & Automated Tests:**
  - `Assets/_Game/Editor/Phase5CameraEnvironmentValidator.cs` (`Tools/Hill Racing/Validate Phase 5 Camera & Environment`)
  - EditMode tests (13 new; 85 total): `CameraSystemTests.cs` (7), `ParallaxAndEnvironmentTests.cs` (5), `Phase5ValidationTests.cs` (1)
  - PlayMode tests (2 new; 17 total): `CameraAndEnvironmentPlayModeTests.cs` (2)
- **Documentation (10 new files):** `CAMERA_ARCHITECTURE.md`, `CAMERA_TRACKING.md`, `CAMERA_ZOOM.md`, `PARALLAX_SYSTEM.md`, `ENVIRONMENT_ARCHITECTURE.md`, `ENVIRONMENT_ART_GUIDELINES.md`, `BACKGROUND_ASSET_INVENTORY.md`, `SCREEN_COMPATIBILITY.md`, `ENVIRONMENT_PERFORMANCE.md`, `PHASE_05_REPORT.md`.

### Changed
- `Assets/_Game/Scenes/Gameplay.unity` (GUID `1a2b3c4d5e6f40018a1b2c3d4e5f0016` preserved): Replaced temporary `DevelopmentFollowCamera` with production `GameplayCameraController`, added `Environment_Countryside` hierarchy and `CameraEnvironmentDebugOverlay`, preserving single `Main Camera`, single `AudioListener`, single `EventSystem`, and Phase 4 `TerrainSystem`. (`VehiclePhysicsTest.unity` remains untouched.)
- `Assets/_Game/Scripts/Terrain/Streaming/TerrainStreamingController.cs`: Added optional `GameplayCameraController` reference so chunk look-ahead accounts for `MaxConfiguredOrthographicSize (7.5)` + `MaxConfiguredLookAhead (5.0)` across ultrawide displays (`21:9`).
- `Assets/_Game/Scripts/Terrain/Streaming/GameplayTerrainBootstrap.cs`: Wired `GameplayCameraController`, `EnvironmentController`, and `CameraEnvironmentDebugOverlay` into `BootstrapRun()` and `ResetRun()` with instant camera snap and environment reset while retaining `DevelopmentFollowCamera` fallback compatibility.
- Updated `ARCHITECTURE.md`, `DEPENDENCIES.md`, `ART_GUIDELINES.md`, `ASSET_INVENTORY.md`, `TERRAIN_STREAMING.md`, `UI_GUIDELINES.md`, `TESTING.md`, `TASKS.md`, `README.md`, and `AGENTS.md`.

---

## [Phase 4 — Procedural Endless Terrain Generation, Rendering, Collision & Chunk Management] — 2026-12-04

### Added
- **Original Countryside Terrain Artwork & URP Materials:**
  - `Assets/_Game/Art/Terrain/Countryside/Soil/TEX_TER_Countryside_Soil.png` (`512×512`, seamless Repeat U & V)
  - `Assets/_Game/Art/Terrain/Countryside/Grass/TEX_TER_Countryside_Grass.png` (`512×128`, seamless Repeat U / Clamp V, scalloped overhang)
  - `Assets/_Game/Materials/Terrain/MAT_Countryside_Soil.mat` (URP Unlit Opaque) & `MAT_Countryside_Grass.mat` (URP Unlit Transparent)
- **Configuration & 14 New Runtime Scripts (`Assets/_Game/Scripts/`):**
  - Configuration: `Configuration/TerrainConfig.cs` & `Assets/_Game/ScriptableObjects/Stages/Terrain_Countryside_Default.asset`
  - Generation: `Terrain/Generation/TerrainDifficultyController.cs`, `TerrainHeightGenerator.cs`
  - Rendering: `Terrain/Rendering/TerrainMeshBuilder.cs`, `GrassMeshBuilder.cs`
  - Collision: `Terrain/Collision/TerrainColliderBuilder.cs`
  - Streaming & Pooling: `Terrain/Streaming/TerrainChunk.cs`, `TerrainChunkPool.cs`, `TerrainGenerator.cs`, `TerrainStreamingController.cs`, `GameplayTerrainBootstrap.cs`
  - Queries: `Terrain/Queries/ITerrainQueryService.cs`, `TerrainQueryService.cs`
  - Debug Overlay: `UI/Controls/TerrainDebugOverlay.cs`
- **Prefabs & Scenes:**
  - `Assets/_Game/Prefabs/Terrain/TerrainChunk.prefab` (pooled `SoilMesh`, `GrassSurface`, static `GroundCollider` on layer `Ground [6]`)
  - `Assets/_Game/Scenes/Development/TerrainGenerationTest.unity` (excluded from production `EditorBuildSettings.asset`)
- **Editor Tooling & Automated Tests:**
  - `Assets/_Game/Editor/Phase4TerrainValidator.cs` (`Tools/Hill Racing/Validate Phase 4 Endless Terrain`)
  - EditMode tests (19 new; 72 total): `TerrainConfigTests.cs`, `TerrainHeightGeneratorTests.cs`, `TerrainMeshAndColliderTests.cs`, `Phase4ValidationTests.cs`
  - PlayMode tests (4 new; 15 total): `TerrainStreamingPlayModeTests.cs`
- **Documentation (8 new files):** `TERRAIN_ARCHITECTURE.md`, `TERRAIN_GENERATION.md`, `TERRAIN_RENDERING.md`, `TERRAIN_COLLISIONS.md`, `TERRAIN_STREAMING.md`, `TERRAIN_DIFFICULTY.md`, `TERRAIN_PERFORMANCE.md`, `PHASE_04_REPORT.md`.

### Changed
- `Assets/_Game/Scenes/Gameplay.unity` (GUID preserved): Integrated endless countryside `TerrainSystem`, `GameplayTerrainBootstrap`, `Vehicle_Jeep` safe terrain spawning, touch/keyboard controls, reset integration, and dual vehicle/terrain dev telemetry overlays.
- `Assets/_Game/Scripts/Vehicles/VehicleResetController.cs`: Added optional `SetCustomResetHandler` / `ClearCustomResetHandler` hook for coordinated terrain + vehicle run resets.
- `Assets/_Game/Scripts/Vehicles/VehicleSpawner.cs`: Ensured instantiated vehicles activate cleanly even if spawned from inactive templates.
- Updated `TERRAIN_SYSTEM.md`, `ARCHITECTURE.md`, `DEPENDENCIES.md`, `ART_GUIDELINES.md`, `ASSET_INVENTORY.md`, `LAYERS_AND_COLLISIONS.md`, `TESTING.md`, `TASKS.md`, `README.md`, and `AGENTS.md`.

---

## [Phase 3 — Vehicle Physics, Suspension, Driving Controls & Playable Prototype] — 2026-12-04

### Added
- **Physics Materials (3 Assets):**
  - `Assets/_Game/PhysicsMaterials/PM_Tire_Default.physicsMaterial2D` (`friction: 1.0`, `bounciness: 0.0`)
  - `Assets/_Game/PhysicsMaterials/PM_Chassis_Default.physicsMaterial2D` (`friction: 0.3`, `bounciness: 0.05`)
  - `Assets/_Game/PhysicsMaterials/PM_Ground_Default.physicsMaterial2D` (`friction: 0.9`, `bounciness: 0.0`)
- **Original Gameplay & Control Artwork (11 PNG Sprites + Sprite `.meta` files):**
  - Jeep (`Assets/_Game/Art/Vehicles/Jeep/`): `SPR_VEH_Jeep_Body`, `FrontWheel`, `RearWheel`, `Suspension` (top-center pivot `(0.5, 1.0)`).
  - Separated Driver (`Assets/_Game/Art/Characters/Driver/`): `SPR_CHAR_Driver_Body`, `Driver_Head`.
  - Mobile Controls (`Assets/_Game/Art/UI/Controls/`): `SPR_UI_Pedal_Gas_Normal`, `Gas_Pressed`, `Brake_Normal`, `Brake_Pressed`, `SPR_UI_Button_Reset`.
- **Configuration & 21 Runtime Scripts (`Assets/_Game/Scripts/`):**
  - Configuration: `Configuration/VehicleConfig.cs` & `Assets/_Game/ScriptableObjects/Vehicles/Vehicle_Jeep_Default.asset`
  - Input: `Input/VehicleInputState.cs`, `IVehicleInputSource.cs`, `VehicleInputResolver.cs`, `KeyboardVehicleInput.cs`, `TouchVehicleInput.cs`, `VehicleInputRouter.cs`
  - Physics: `Physics/VehicleDriveLogic.cs`, `WheelGroundSensor.cs`, `VehicleGroundState.cs`, `VehicleSuspension.cs`, `WheelMotorController.cs`, `AirRotationController.cs`
  - Vehicles & Track: `Vehicles/VehicleController.cs`, `VehicleVisualController.cs`, `VehicleSpawner.cs`, `VehicleResetController.cs`, `DevelopmentTestTrack.cs`
  - Temporary Camera & Controls UI: `Camera/DevelopmentFollowCamera.cs`, `UI/Controls/PedalButton.cs`, `UI/Controls/VehicleDebugOverlay.cs`
- **Prefabs & Temporary Development Test Scene:**
  - `Assets/_Game/Prefabs/Vehicles/Vehicle_Jeep.prefab` (non-nested `Chassis`/`FrontWheel`/`RearWheel`, dual `WheelJoint2D`, separated driver visuals, dynamic suspension struts)
  - `Assets/_Game/Prefabs/UI/VehicleControls.prefab` (safe-area responsive multi-touch Gas/Brake pedals, Reset button, optional telemetry overlay)
  - `Assets/_Game/Scenes/Development/VehiclePhysicsTest.unity` (10-section + 40° stress-slope temporary physics track; excluded from production `EditorBuildSettings.asset`)
- **Editor Tooling & Automated Tests:**
  - `Assets/_Game/Editor/Phase3VehicleValidator.cs` (`Tools/Hill Racing/Validate Phase 3 Vehicle Physics`)
  - EditMode tests (27 new; 53 total): `VehicleConfigTests.cs`, `VehicleInputResolverTests.cs`, `VehicleDriveLogicTests.cs`, `Phase3ValidationTests.cs`
  - PlayMode tests (6 new; 11 total): `VehiclePhysicsPlayModeTests.cs`
- **Documentation (6 new files):** `VEHICLE_ARCHITECTURE.md`, `VEHICLE_CONTROLS.md`, `SUSPENSION_SYSTEM.md`, `VEHICLE_TEST_TRACK.md`, `VEHICLE_TUNING.md`, `PHASE_03_REPORT.md`.

### Changed
- `Assets/_Game/Scripts/HillRacing.Runtime.asmdef`, `HillRacing.Editor.asmdef`, `HillRacing.Tests.EditMode.asmdef`, `HillRacing.Tests.PlayMode.asmdef`: Added assembly reference to pre-installed `Unity.InputSystem`.
- Updated `VEHICLE_PHYSICS.md`, `ARCHITECTURE.md`, `DEPENDENCIES.md`, `ASSET_INVENTORY.md`, `LAYERS_AND_COLLISIONS.md`, `TESTING.md`, `TASKS.md`, `README.md`, and `AGENTS.md`.

---

## [Phase 2 — Professional Splash Screen & Loading Screen] — 2026-12-04

### Added
- **Original 2D Cartoon Artwork (24 PNG Sprites + Sprite `.meta` files):**
  - Backgrounds (`Assets/_Game/Art/Backgrounds/Loading/`): `SPR_BG_Loading_Sky`, `Sun`, `CloudA`, `CloudB`, `FarMountains`, `NearMountains`, `NearHills`, `Tree`, `Bush`, `Terrain`, `GrassStrip`, `ForegroundTuft`.
  - Separated Vehicle (`Assets/_Game/Art/Vehicles/Loading/`): `SPR_VEH_Loading_JeepBody`, `FrontWheel`, `RearWheel`, `Suspension`, `Shadow`, `SPR_VFX_Loading_ExhaustPuff`.
  - Separated Driver (`Assets/_Game/Art/Characters/Loading/`): `SPR_CHAR_Loading_DriverBody`, `DriverHead`.
  - Branding & Loading UI (`Assets/_Game/Art/UI/Branding/`, `Art/UI/Loading/`): `SPR_UI_StudioLogo` ("Apex Trail Studios" placeholder), `SPR_UI_GameLogo` ("Hill Climb Race"), `SPR_UI_ProgressBar_Frame`, `SPR_UI_ProgressBar_Fill`.
- **Configuration & Core Startup Scripts:**
  - `Assets/_Game/Scripts/Configuration/LoadingScreenConfig.cs` & `Assets/_Game/ScriptableObjects/Configuration/LoadingScreenConfig.asset`
  - `Assets/_Game/Scripts/Core/Startup/StartupProgressCalculator.cs`
  - `Assets/_Game/Scripts/Core/Startup/IAsyncSceneOperation.cs`
  - `Assets/_Game/Scripts/Core/Startup/SceneLoadingService.cs`
  - `Assets/_Game/Scripts/Core/Startup/StartupCoordinator.cs`
- **Loading UI, Animation, Safe-Area & Transition Scripts:**
  - `Assets/_Game/Scripts/UI/Loading/SplashScreenController.cs`
  - `Assets/_Game/Scripts/UI/Loading/LoadingScreenController.cs`
  - `Assets/_Game/Scripts/UI/Loading/LoadingProgressPresenter.cs`
  - `Assets/_Game/Scripts/UI/Loading/LoadingBackgroundAnimator.cs`
  - `Assets/_Game/Scripts/UI/Loading/LoadingVehicleAnimator.cs`
  - `Assets/_Game/Scripts/UI/Loading/SafeAreaController.cs`
  - `Assets/_Game/Scripts/UI/Loading/ScreenTransitionController.cs`
  - `Assets/_Game/Scripts/UI/Loading/LoadingTipsController.cs`
- **Prefabs:**
  - `Assets/_Game/Prefabs/UI/LoadingVehicle.prefab`
  - `Assets/_Game/Prefabs/UI/SplashScreen.prefab`
  - `Assets/_Game/Prefabs/UI/LoadingScreen.prefab`
- **Editor Tooling & Automated Tests:**
  - `Assets/_Game/Editor/Phase2StartupValidator.cs`
  - `Assets/_Game/Tests/EditMode/LoadingScreenConfigTests.cs`
  - `Assets/_Game/Tests/EditMode/StartupProgressCalculatorTests.cs`
  - `Assets/_Game/Tests/EditMode/SceneLoadingServiceTests.cs`
  - `Assets/_Game/Tests/EditMode/Phase2ValidationTests.cs`
  - `Assets/_Game/Tests/PlayMode/StartupFlowPlayModeTests.cs`
- **Documentation (5 new files):** `SPLASH_SCREEN.md`, `LOADING_SCREEN.md`, `LOADING_ARCHITECTURE.md`, `LOADING_ASSETS.md`, `PHASE_02_REPORT.md`.

### Changed
- `Assets/_Game/Scenes/Bootstrap.unity`: Upgraded to full Phase 2 startup hierarchy (`Main Camera`, `EventSystem` with `InputSystemUIInputModule`, `ApplicationRoot` with `AppBootstrapper` + `StartupCoordinator` + optional `AudioSource`, and `StartupCanvas` with `SplashScreen`, 14-layer `LoadingScreen`, and `TransitionOverlay`).
- `Assets/_Game/Scripts/Core/AppBootstrapper.cs`: Added optional `StartupCoordinator` handoff while retaining full backwards compatibility when `startupCoordinator` is unassigned.
- `Assets/_Game/Scripts/Core/GameState.cs`: Appended `GameState.Splash = 7`.
- `Assets/_Game/Scripts/HillRacing.Runtime.asmdef`, `HillRacing.Editor.asmdef`, `HillRacing.Tests.EditMode.asmdef`, `HillRacing.Tests.PlayMode.asmdef`: Added assembly references to pre-installed `UnityEngine.UI` and `Unity.TextMeshPro`.
- Updated `README.md`, `AGENTS.md`, `ARCHITECTURE.md`, `ASSET_INVENTORY.md`, `DEPENDENCIES.md`, `UI_GUIDELINES.md`, `TESTING.md`, and `TASKS.md`.

---

## [Phase 1 — Project Foundation] — 2026-12-04

### Added
- **Folder Hierarchy:** Created 58 directories under `Assets/_Game/` and `Documentation/` with `.gitkeep` markers in empty leaf folders.
- **Version Control:** Created Unity-compatible `.gitignore` excluding `Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, IDE files, build outputs, and signing keystores while preserving `Assets/`, `.meta`, `Packages/`, `ProjectSettings/`, and `Documentation/`.
- **Assemblies:**
  - `Assets/_Game/Scripts/HillRacing.Runtime.asmdef`
  - `Assets/_Game/Editor/HillRacing.Editor.asmdef`
  - `Assets/_Game/Tests/EditMode/HillRacing.Tests.EditMode.asmdef`
  - `Assets/_Game/Tests/PlayMode/HillRacing.Tests.PlayMode.asmdef`
- **Configuration & Core Scripts:**
  - `Assets/_Game/Scripts/Configuration/GameConfig.cs`
  - `Assets/_Game/ScriptableObjects/Configuration/GameConfig.asset`
  - `Assets/_Game/Scripts/Core/GameState.cs`
  - `Assets/_Game/Scripts/Core/IGameStateService.cs`
  - `Assets/_Game/Scripts/Core/GameStateManager.cs`
  - `Assets/_Game/Scripts/Core/ISceneLoader.cs`
  - `Assets/_Game/Scripts/Core/SceneLoaderService.cs`
  - `Assets/_Game/Scripts/Core/GameLogger.cs`
  - `Assets/_Game/Scripts/Core/AppServices.cs`
  - `Assets/_Game/Scripts/Core/AppBootstrapper.cs`
  - `Assets/_Game/Editor/Phase1FoundationValidator.cs`
- **Foundational Scenes:**
  - `Assets/_Game/Scenes/Bootstrap.unity` (Orthographic URP camera + `AppBootstrapper` referencing `GameConfig.asset`)
  - `Assets/_Game/Scenes/MainMenu.unity` (Minimal orthographic URP camera)
  - `Assets/_Game/Scenes/Gameplay.unity` (Minimal orthographic URP camera)
- **Automated Smoke Tests:**
  - `Assets/_Game/Tests/EditMode/GameConfigTests.cs`
  - `Assets/_Game/Tests/EditMode/GameStateManagerTests.cs`
  - `Assets/_Game/Tests/EditMode/AppServicesTests.cs`
  - `Assets/_Game/Tests/EditMode/FoundationValidationTests.cs`
  - `Assets/_Game/Tests/PlayMode/AppBootstrapperSmokeTests.cs`
- **Documentation (21 files):** `README.md`, `AGENTS.md`, and 19 files in `Documentation/` (`PROJECT_AUDIT.md`, `GAME_DESIGN.md`, `IMPLEMENTATION_PLAN.md`, `ARCHITECTURE.md`, `DEPENDENCIES.md`, `PROJECT_SETTINGS.md`, `FOLDER_STRUCTURE.md`, `LAYERS_AND_COLLISIONS.md`, `ART_GUIDELINES.md`, `ASSET_INVENTORY.md`, `UI_GUIDELINES.md`, `VEHICLE_PHYSICS.md`, `TERRAIN_SYSTEM.md`, `SAVE_SYSTEM.md`, `ECONOMY.md`, `TESTING.md`, `TASKS.md`, `CHANGELOG.md`, `PHASE_01_REPORT.md`).

### Changed
- `ProjectSettings/ProjectSettings.asset`: Updated `defaultScreenWidth`/`Height` from `1024×768` to `1920×1080`; disabled Portrait and PortraitUpsideDown autorotation so only Landscape Left and Landscape Right are enabled.
- `ProjectSettings/EditorSettings.asset`: Set `m_DefaultBehaviorMode` from `0` (3D) to `1` (2D).
- `ProjectSettings/TagManager.asset`: Added 7 physics layers (`Ground`..`Trigger` at indices `6..12`) and 12 ordered sorting layers (`Sky`..`UI`) while preserving all existing tags and built-in layers.
- `ProjectSettings/Physics2DSettings.asset`: Updated `m_LayerCollisionMatrix` to a verified symmetric 32-layer matrix supporting wheel/body/driver terrain interaction and trigger collectibles while preventing internal vehicle/driver collisions.
- `ProjectSettings/EditorBuildSettings.asset`: Registered `Bootstrap.unity` (index 0), `MainMenu.unity` (index 1), and `Gameplay.unity` (index 2) as enabled; preserved `GetStarted_Scene.unity` disabled at index 3.
