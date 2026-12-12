# Phase 2 Loading & Splash Screen Assets

**Authorship & Licensing:** All 24 PNG sprite assets below were newly authored specifically for this project via original procedural 2D vector drawing scripts (`System.Drawing` anti-aliased Bezier paths, gradients, and outlines). **100% original project-owned artwork — zero copyrighted assets, zero Fingersoft trademarks, zero third-party rips.**

**Art Status Honesty Notice:** All 24 assets are clearly classified as **Original Procedural Vector Art (Provisional / Upgradeable Placeholder)** — visually cohesive, correctly dimensioned, separated into independent layers, and ready for runtime testing, while designed to be drop-in replaceable with hand-illustrated studio final art in a future art pass without changing prefabs or code.

---

## Complete Phase 2 Asset Inventory (24 Sprites)

All assets are configured via deterministic `.png.meta` `TextureImporter` files with:
- `Texture Type`: `Sprite (2D and UI)` (`textureType: 8`, `spriteMode: 1`)
- `Pixels Per Unit`: `100`
- `Filter Mode`: `Bilinear` (`filterMode: 1`), `Mipmaps`: Disabled (`enableMipMap: 0`), `Alpha Is Transparency`: Enabled
- `Mobile Overrides (Android & iOS)`: `ASTC 4×4` for crisp UI/logos, `ASTC 6×6` for backgrounds, vehicles, and props

| # | Asset Name | File Path (`Assets/_Game/...`) | Dimensions | Wrap U | Mobile Compression | Source / License | Status |
|---|---|---|---|---|---|---|---|
| 1 | Sky Background | `Art/Backgrounds/Loading/SPR_BG_Loading_Sky.png` | `1920 × 1080` | Clamp | ASTC 6×6 | Original Procedural Vector / Project-Owned | Provisional Placeholder |
| 2 | Cartoon Sun | `Art/Backgrounds/Loading/SPR_BG_Loading_Sun.png` | `512 × 512` | Clamp | ASTC 6×6 | Original Procedural Vector / Project-Owned | Provisional Placeholder |
| 3 | Cloud Variant A | `Art/Backgrounds/Loading/SPR_BG_Loading_CloudA.png` | `512 × 256` | Clamp | ASTC 6×6 | Original Procedural Vector / Project-Owned | Provisional Placeholder |
| 4 | Cloud Variant B | `Art/Backgrounds/Loading/SPR_BG_Loading_CloudB.png` | `512 × 256` | Clamp | ASTC 6×6 | Original Procedural Vector / Project-Owned | Provisional Placeholder |
| 5 | Far Mountains | `Art/Backgrounds/Loading/SPR_BG_Loading_FarMountains.png` | `2048 × 1024` | Repeat | ASTC 6×6 | Original Procedural Vector / Project-Owned | Provisional Placeholder |
| 6 | Near Mountains | `Art/Backgrounds/Loading/SPR_BG_Loading_NearMountains.png` | `2048 × 1024` | Repeat | ASTC 6×6 | Original Procedural Vector / Project-Owned | Provisional Placeholder |
| 7 | Rolling Green Hills | `Art/Backgrounds/Loading/SPR_BG_Loading_NearHills.png` | `2048 × 1024` | Repeat | ASTC 6×6 | Original Procedural Vector / Project-Owned | Provisional Placeholder |
| 8 | Cartoon Tree | `Art/Backgrounds/Loading/SPR_BG_Loading_Tree.png` | `512 × 1024` | Clamp | ASTC 6×6 | Original Procedural Vector / Project-Owned | Provisional Placeholder |
| 9 | Cartoon Bush | `Art/Backgrounds/Loading/SPR_BG_Loading_Bush.png` | `256 × 256` | Clamp | ASTC 6×6 | Original Procedural Vector / Project-Owned | Provisional Placeholder |
| 10 | Dirt Terrain | `Art/Backgrounds/Loading/SPR_BG_Loading_Terrain.png` | `2048 × 512` | Repeat | ASTC 6×6 | Original Procedural Vector / Project-Owned | Provisional Placeholder |
| 11 | Grass Strip | `Art/Backgrounds/Loading/SPR_BG_Loading_GrassStrip.png` | `1024 × 128` | Repeat | ASTC 6×6 | Original Procedural Vector / Project-Owned | Provisional Placeholder |
| 12 | Foreground Tuft | `Art/Backgrounds/Loading/SPR_BG_Loading_ForegroundTuft.png` | `512 × 256` | Clamp | ASTC 6×6 | Original Procedural Vector / Project-Owned | Provisional Placeholder |
| 13 | Jeep Body | `Art/Vehicles/Loading/SPR_VEH_Loading_JeepBody.png` | `1024 × 512` | Clamp | ASTC 6×6 | Original Procedural Vector / Project-Owned | Provisional Placeholder |
| 14 | Front Wheel | `Art/Vehicles/Loading/SPR_VEH_Loading_FrontWheel.png` | `256 × 256` | Clamp | ASTC 6×6 | Original Procedural Vector / Project-Owned | Provisional Placeholder |
| 15 | Rear Wheel | `Art/Vehicles/Loading/SPR_VEH_Loading_RearWheel.png` | `256 × 256` | Clamp | ASTC 6×6 | Original Procedural Vector / Project-Owned | Provisional Placeholder |
| 16 | Suspension Strut | `Art/Vehicles/Loading/SPR_VEH_Loading_Suspension.png` | `128 × 256` | Clamp | ASTC 6×6 | Original Procedural Vector / Project-Owned | Provisional Placeholder |
| 17 | Vehicle Shadow | `Art/Vehicles/Loading/SPR_VEH_Loading_Shadow.png` | `512 × 128` | Clamp | ASTC 6×6 | Original Procedural Vector / Project-Owned | Provisional Placeholder |
| 18 | Exhaust Puff | `Art/Vehicles/Loading/SPR_VFX_Loading_ExhaustPuff.png` | `128 × 128` | Clamp | ASTC 6×6 | Original Procedural Vector / Project-Owned | Provisional Placeholder |
| 19 | Driver Body | `Art/Characters/Loading/SPR_CHAR_Loading_DriverBody.png` | `256 × 512` | Clamp | ASTC 6×6 | Original Procedural Vector / Project-Owned | Provisional Placeholder |
| 20 | Driver Head | `Art/Characters/Loading/SPR_CHAR_Loading_DriverHead.png` | `256 × 256` | Clamp | ASTC 6×6 | Original Procedural Vector / Project-Owned | Provisional Placeholder |
| 21 | Studio Logo ("Apex Trail Studios") | `Art/UI/Branding/SPR_UI_StudioLogo.png` | `1024 × 1024` | Clamp | ASTC 4×4 | Original Procedural Vector / Project-Owned | Temporary Original Placeholder |
| 22 | Game Logo ("Hill Climb Race") | `Art/UI/Branding/SPR_UI_GameLogo.png` | `1600 × 600` | Clamp | ASTC 4×4 | Original Procedural Vector / Project-Owned | Provisional Placeholder |
| 23 | Progress Bar Frame | `Art/UI/Loading/SPR_UI_ProgressBar_Frame.png` | `1024 × 128` | Clamp | ASTC 4×4 | Original Procedural Vector / Project-Owned | Provisional Placeholder |
| 24 | Progress Bar Fill | `Art/UI/Loading/SPR_UI_ProgressBar_Fill.png` | `1024 × 128` | Clamp | ASTC 4×4 | Original Procedural Vector / Project-Owned | Provisional Placeholder |

---

## Optional Audio Assets (Phase 2)

No audio clip files were bundled during Phase 2. `LoadingScreenConfig.asset` exposes optional slots (`studioLogoAudioClip`, `loadingIntroAudioClip`, `loadingMusicClip`) and `StartupCoordinator` operates cleanly and silently until original audio assets are created in Phase 14.
