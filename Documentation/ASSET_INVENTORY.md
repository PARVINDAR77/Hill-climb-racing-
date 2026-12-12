# Asset Inventory — Hill Climb Race

**Status:** Updated through Phase 15 — **150 original procedural PNG art assets**, **21 original 16-bit PCM WAV audio clips**, **12 URP terrain materials**, and **8 `PhysicsMaterial2D` assets** implemented across Phases 2–15. All artwork and audio are explicitly documented as **Provisional Original Assets** (100% copyright-free; replaceable 1:1 in-place preserving `.meta` GUIDs; see [ASSET_LICENSES.md](ASSET_LICENSES.md)).

---

## 1. Planned Visual Asset Matrix

| Category | Asset Item | Target Folder (`Assets/_Game/...`) | Sorting Layer | Target Dimensions (px @ 100 PPU) | Phase | Status |
|---|---|---|---|---|---|---|
| **Backgrounds** | Countryside sky backdrop (`SPR_ENV_Countryside_SkyGradient.png`) | `Art/Environments/Countryside/Sky/` | `Sky` (`Z = 10.0`) | `1024×1024` (camera-locked sky gradient) | Phase 5 (Countryside), 13 (Other biomes) | **Implemented (Phase 5 — Provisional Original Cartoon Art; see `BACKGROUND_ASSET_INVENTORY.md`)** |
| **Backgrounds** | Countryside drifting clouds (`SPR_ENV_Countryside_Cloud_01..04.png`) | `Art/Environments/Countryside/Clouds/` | `Clouds` (`Z = 8.0`) | `512×256` (4 soft puffy variants) | Phase 5, 13 | **Implemented (Phase 5 — 4 Variants)** |
| **Backgrounds** | Countryside distant mountain silhouette (`SPR_ENV_Countryside_DistantMountains.png`) | `Art/Environments/Countryside/Mountains/` | `FarBackground` (`Z = 6.0`) | `2048×1024` (seamless X, Repeat U / Clamp V) | Phase 5, 13 | **Implemented (Phase 5)** |
| **Backgrounds** | Countryside far & near rolling hills (`SPR_ENV_Countryside_FarHills.png`, `NearHills.png`) | `Art/Environments/Countryside/Hills/` | `FarBackground` (`Z = 4.5`) / `NearBackground` (`Z = 3.0`) | `2048×1024` each (seamless X, Repeat U / Clamp V) | Phase 5, 13 | **Implemented (Phase 5 — 2 Layers)** |
| **Backgrounds** | Foreground silhouette tufts (optional per biome) | `Art/Environments/<Biome>/Foreground/` | `Foreground` | `1024×256` | Phase 13 (Deferred — omitted in Countryside for clean road readability) | Planned / Optional |
| **Terrain** | Countryside repeating soil texture (`TEX_TER_Countryside_Soil.png`) + `MAT_Countryside_Soil.mat` | `Art/Terrain/Countryside/Soil/` & `Materials/Terrain/` | `Terrain` (Order 0, `Z = 0.2`) | `512×512` (Repeat U & V, URP Unlit Opaque) | Phase 4 | **Implemented (Provisional Original Cartoon Art)** |
| **Terrain** | Countryside scalloped grass ribbon (`TEX_TER_Countryside_Grass.png`) + `MAT_Countryside_Grass.mat` | `Art/Terrain/Countryside/Grass/` & `Materials/Terrain/` | `Terrain` (Order 1, `Z = 0.1`) | `512×128` (Repeat U / Clamp V, URP Unlit Transparent) | Phase 4 | **Implemented (Provisional Original Cartoon Art)** |
| **Terrain (All 6 Biomes)** | Soil & Surface Cap textures + URP materials + `PhysicsMaterial2D` for Desert, Arctic, Moon, Highway & Cave | `Art/Terrain/<Biome>/`, `Materials/Terrain/`, `PhysicsMaterials/` | `Terrain` | `512×512` / `512×128` (`10` PNGs, `10` mats, `5` physics mats) | Phase 11 | **Implemented (Provisional Original Cartoon Art)** |
| **Environment (All 6 Biomes)** | Biome skies, seamless distant/far/near hills, biome decorations & stage preview cards (`Desert`, `Arctic`, `Moon`, `Highway`, `Cave` + `Countryside` preview) | `Art/Environments/<Biome>/` | `Sky`..`Environment` | `256×256` to `2048×1024` (`36` new PNGs) | Phase 11 | **Implemented (Provisional Original Cartoon Art)** |
| **Vehicles (9 Additional)** | DirtBike, MonsterTruck, Tractor, RaceCar, Bus, RallyCar, HeavyTruck, Snowmobile, ElectricBuggy (body + wheel each) | `Art/Vehicles/<Vehicle>/` | `Vehicle` | `1024×512` body / `256×256` wheel (`18` PNGs) | Phase 10 | **Implemented (Provisional Original Cartoon Art)** |
| **Collectibles** | 4 Coin value tiers (`5/25/100/500`) + Fuel Can (`SPR_COL_Coin_*`, `SPR_COL_FuelCan`) | `Art/Collectibles/` | `Collectibles` | `128×128` (`5` PNGs) | Phase 6 | **Implemented (Provisional Original Cartoon Art)** |
| **UI / HUD & Branding** | 13 HUD/Upgrade icons, 6 rounded buttons/panels/bars, AppIcon (`512×512`) & FeatureGraphic (`1024×500`) | `Art/UI/HUD/`, `Art/UI/Branding/` | `UI` | `128×128` to `1024×500` (`21` PNGs) | Phases 8, 9, 15 | **Implemented (Provisional Original Cartoon Art)** |
| **Particles / VFX** | DustPuff, ExhaustSmoke, CoinSparkle, FuelGlow, CrashBurst, SnowFlake, SandPuff | `Art/Effects/` | `Effects` | `128×128` (`7` PNGs) | Phase 13 | **Implemented (Provisional Original VFX)** |
| **Audio (21 WAV Clips)** | 4 Music loops (Streaming), 2 Engine loops, 11 Gameplay SFX, 4 UI SFX | `Audio/{Music,Engines,SFX,UI}/` | — | `22050 Hz` 16-bit PCM mono `.wav` (`21` clips) | Phase 13 | **Implemented (Provisional Original Procedural Audio)** |
| **Environment** | Countryside trees (`Tree_Large`, `Medium`, `Small`), bushes (`Bush_01..02`), grass cluster, flowers & stone (8 sprites) | `Art/Environments/Countryside/{Trees,Bushes,Decorations}/` | `NearBackground` (`Z = 2.0`) & `Environment` (`Z = 0.05`) | `128×128` to `512×768` (bottom-center pivot `(0.5, 0.0)`) | Phase 5, 13 | **Implemented (Phase 5 — 8 Countryside Sprites; distance signposts/fences deferred to Phases 6/13)** |
| **Vehicles** | Starter Hill Jeep — Body (`SPR_VEH_Jeep_Body.png`) | `Art/Vehicles/Jeep/` | `Vehicle` | `1024×512` (scaled `0.406` in prefab) | Phase 3 | **Implemented (Original Vector Art)** |
| **Vehicles** | Starter Hill Jeep — Front & Rear Wheels (`SPR_VEH_Jeep_FrontWheel.png`, `RearWheel.png`) | `Art/Vehicles/Jeep/` | `Vehicle` | `256×256` (scaled `0.30` in prefab) | Phase 3 | **Implemented (Original Vector Art)** |
| **Vehicles** | Starter Hill Jeep — Suspension Strut (`SPR_VEH_Jeep_Suspension.png`) | `Art/Vehicles/Jeep/` | `Vehicle` | `128×256` (top-center pivot `(0.5, 1.0)`) | Phase 3 | **Implemented (Original Vector Art)** |
| **Vehicles** | Additional vehicles (Motocross, Monster Truck, Rally Car, etc.) | `Art/Vehicles/*` | `Vehicle` | `512×256` / `256×256` | Phase 13 | Planned |
| **Characters** | Driver torso & arms (`SPR_CHAR_Driver_Body.png`) | `Art/Characters/Driver/` | `Driver` | `256×512` | Phase 3 (visual) / Phase 7 (physics) | **Implemented Visual (Phase 3); Physics Rig Planned (Phase 7)** |
| **Characters** | Driver head & helmet (`SPR_CHAR_Driver_Head.png`) | `Art/Characters/Driver/` | `Driver` | `256×256` | Phase 3 (visual) / Phase 7 (physics) | **Implemented Visual (Phase 3); Physics Rig Planned (Phase 7)** |
| **Collectibles** | Coin sprites (5, 25, 100, 500 value tiers) | `Art/Collectibles/` | `Collectibles` | `128×128` | Phase 6 | Planned |
| **Collectibles** | Fuel can pickup sprite | `Art/Collectibles/` | `Collectibles` | `128×128` | Phase 6 | Planned |
| **UI** | Gas pedal (`SPR_UI_Pedal_Gas_Normal.png`, `Gas_Pressed.png`) | `Art/UI/Controls/` | `UI` | `256×256` | Phase 3 | **Implemented (Original Cartoon Art)** |
| **UI** | Brake pedal (`SPR_UI_Pedal_Brake_Normal.png`, `Brake_Pressed.png`) | `Art/UI/Controls/` | `UI` | `256×256` | Phase 3 | **Implemented (Original Cartoon Art)** |
| **UI** | Reset button icon (`SPR_UI_Button_Reset.png`) | `Art/UI/Controls/` | `UI` | `128×128` | Phase 3 | **Implemented (Original Cartoon Art)** |
| **Physics Materials** | `PM_Tire_Default`, `PM_Chassis_Default`, `PM_Ground_Default` | `PhysicsMaterials/` | — | Unity `PhysicsMaterial2D` assets | Phase 3 | **Implemented (Phase 3)** |
| **UI** | RPM / Boost gauges, fuel bar frame & fill, pause/replay icons | `Art/UI/` | `UI` | 9-sliced `128×128` to `512×128` | Phase 8, 9 | Planned |
| **UI** | Upgrade icons (Engine, Suspension, Tires, 4WD/Fuel) | `Art/Icons/` | `UI` | `128×128` | Phase 11 | Planned |
| **UI / Branding** | Original Game Logo, Studio Logo, Progress Bar Frame & Fill, 14-layer Loading Screen Art & Separated Loading Vehicle | `Art/Backgrounds/Loading/`, `Art/Vehicles/Loading/`, `Art/Characters/Loading/`, `Art/UI/Branding/`, `Art/UI/Loading/` | `UI` (Canvas) | 24 sprites (`128×128` to `2048×1024`) | Phase 2 | **Implemented (Provisional Original Vector Art — see `LOADING_ASSETS.md`)** |
| **Particles** | Dirt clods, exhaust smoke puff, spark, coin glint, snow/sand | `Art/Particles/` | `Effects` | `64×64` to `128×128` | Phase 14 | Planned |

---

## 2. Planned Audio Asset Matrix

| Category | Asset Item | Target Folder (`Assets/_Game/Audio/...`) | Format / Load Type | Phase | Status |
|---|---|---|---|---|---|
| **Engine** | Idle & revving loop (per vehicle class) | `Audio/Engine/` | WAV/OGG, Decompress On Load / Compressed In Memory | Phase 14 | Planned |
| **SFX** | Coin pickup, fuel refill, low-fuel alarm, stunt fanfare, suspension thud, neck/crash impact | `Audio/SFX/` | WAV/OGG, Decompress On Load (short clips) | Phase 14 | Planned |
| **UI** | Button click, upgrade wrench/cash register, unlock fanfare, error buzz | `Audio/UI/` | WAV/OGG, Decompress On Load | Phase 14 | Planned |
| **Music** | Main menu loop & stage theme loops | `Audio/Music/` | OGG/Vorbis, Streaming | Phase 14 | Planned |
| **Environment** | Subtle wind / ambience loops | `Audio/Environment/` | OGG/Vorbis, Streaming | Phase 14 | Planned |

---

## 3. Reusable Pre-Existing Assets Verified in Audit

| Asset | Existing Path | Usage |
|---|---|---|
| TextMeshPro Essential Settings & Fonts | `Assets/TextMesh Pro/Resources/` | Retained for all future TextMeshPro UI components |
| Inter-Variable SDF Font | `Assets/SourceFiles/Fonts/Inter-Variable SDF.asset` | Optional clean sans-serif UI font candidate |
