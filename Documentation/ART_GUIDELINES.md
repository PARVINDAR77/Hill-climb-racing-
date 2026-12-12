# Art & Visual Guidelines — Hill Climb Race

**Status:** Active Visual Standard (Phases 2–5 provisional original art implemented under these rules; see [ENVIRONMENT_ART_GUIDELINES.md](ENVIRONMENT_ART_GUIDELINES.md) for detailed Phase 5 Countryside palette, atmospheric perspective, and depth separation rules)

---

## 1. Visual Identity & Originality Policy

- **100% Original Content:** All sprites, palettes, vehicle silhouettes, driver designs, fonts, logos, particles, and UI art must be newly authored or properly licensed original assets. Do **NOT** download, trace, extract, or reuse copyrighted assets from *Hill Climb Racing* or any third-party game.
- **Art Direction:** Bright, clean, high-contrast 2D cartoon vector/painted style optimized for quick readability on small mobile screens at high horizontal speeds.
- **Silhouette Clarity:** Strong foreground/background value separation:
  - Sky and distant parallax layers use lower saturation and softer contrast.
  - Drivable terrain cap (grass, snow, asphalt, sand) uses crisp top edges so slope angle changes are readable at a glance.
  - Vehicles, wheels, fuel cans, and coins use saturated colors and subtle dark outlines (2–4 px at source resolution) so they pop against any biome.

---

## 2. Scale, Resolution & Import Conventions

| Parameter | Standard | Notes |
|---|---|---|
| Pixels Per Unit (PPU) | **`100` PPU** | Universal baseline across vehicles, terrain tiles, props, and collectibles |
| Reference Viewport | `1920 × 1080` (Orthographic Camera `size = 5` -> 10 world units tall) | 100 PPU × 10 units = 1000–1080 vertical pixels at 1× scale |
| File Format | `.png` (32-bit RGBA with clean alpha, no stray halo fringe) | Prefer `.svg` / vector master files kept outside `Assets/` or exported at 2× |
| Texture Type | `Sprite (2D and UI)` | Defaulted by `EditorSettings.asset` (`m_DefaultBehaviorMode: 1`) |
| Filter Mode | `Bilinear` (smooth cartoon curves) | Use `Point` only for intentional pixel-art debug placeholders |
| Mipmaps | Disabled (`generateMipMaps = false`) for 2D sprites & UI | Prevents blurry sprites at varied mobile aspect ratios |
| Wrap Mode | `Clamp` (default); `Repeat` strictly for tileable terrain fills and scrolling sky/ground textures | Avoid edge seam artifacts |
| Mobile Compression | **ASTC 6×6** (default sprites/backgrounds), **ASTC 4×4** (UI icons, crisp text/logos) on Android & iOS | Balances visual crispness with mobile VRAM budget |
| Max Texture Size | `2048` for sprite atlases/backgrounds; `512` or `1024` for individual vehicles; `256` for icons/collectibles | Pack sprites into `SpriteAtlas` assets in later phases to minimize draw calls |

---

## 3. Pivot & Component Separation Conventions

| Category | Pivot Convention | Component Separation |
|---|---|---|
| Vehicle Body | Bottom-center or center-of-mass `(0.5, 0.35)` | Separate chassis body from wheels, suspension struts, and optional roof/spoiler |
| Vehicle Wheels | Exact geometric center `(0.5, 0.5)` | Circular rim + tire tread so rotation around Z is visually eccentric-free |
| Suspension Parts | Mount point `(0.5, 1.0)` or center `(0.5, 0.5)` | Separate spring/arm sprites for dynamic stretching or hinge positioning |
| Driver | Separate **Torso/Seat** `(0.5, 0.2)` and **Head/Helmet** `(0.5, 0.15)` (neck pivot) | Allows physics-driven head bobbing, whiplash, and crash detection |
| Collectibles (Coins, Fuel) | Center `(0.5, 0.5)` | Clean square power-of-two bounds (e.g., `128×128`) |
| Environment Props (Trees, Rocks, Signs) | Bottom-center `(0.5, 0.0)` | Simplifies snapping props flush onto terrain slope normals |
| Parallax Layers | Bottom-left or center with horizontally seamless left/right edges | Tileable along X with zero visible seam |

---

## 4. Naming Rules

- `SPR_BG_<Biome>_<Layer>.png` / `SPR_ENV_<Biome>_<Element>.png` (e.g., `SPR_ENV_Countryside_SkyGradient.png`, `SPR_ENV_Countryside_DistantMountains.png`, `SPR_ENV_Countryside_Tree_Large.png` — implemented across 16 Phase 5 sprites; see [BACKGROUND_ASSET_INVENTORY.md](BACKGROUND_ASSET_INVENTORY.md))
- `SPR_VEH_<VehicleId>_Body.png`, `SPR_VEH_<VehicleId>_Wheel.png`, `SPR_VEH_<VehicleId>_Suspension.png`
- `SPR_CHAR_<DriverId>_Torso.png`, `SPR_CHAR_<DriverId>_Head.png`
- `SPR_TER_<Biome>_Fill.png` / `TEX_TER_<Biome>_Soil.png` (tileable `Repeat` U & V texture), `TEX_TER_<Biome>_Grass.png` (tileable `Repeat` U, `Clamp` V top cap)
  - Countryside baseline palette (implemented in Phase 4): Bright grass `#79B943`, Main grass `#559D36`, Dark grass edge `#34732B`, Upper soil `#B37B48`, Lower soil `#805332`, Stone details `#704C32`.
- `SPR_COL_Coin_Gold.png`, `SPR_COL_FuelCan.png`
- `SPR_UI_<Element>.png` (e.g., `SPR_UI_Pedal_Gas_Normal.png`, `SPR_UI_Pedal_Gas_Pressed.png`)
- `SPR_VFX_<Effect>.png` (e.g., `SPR_VFX_DustPuff.png`, `SPR_VFX_Spark.png`)
