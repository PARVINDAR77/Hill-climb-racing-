# Environment Art Guidelines — Hill Climb Race

**Phase:** Phase 5 — Countryside Environment Design  
**Status:** Active Visual Standard (16 provisional original cartoon assets authored in Phase 5)

---

## 1. Visual Hierarchy & Depth Separation

To guarantee instant driving readability on small mobile screens at high horizontal speeds, background layers decrease in saturation and contrast with distance while playable terrain and the vehicle remain bold and high-contrast:

| Depth Band | Visual Role | Color Palette | Contrast & Detail |
|---|---|---|---|
| **Sky** | Calm daytime backdrop | `#70BFEA` upper → `#A9DDF5` mid → `#E4F5FC` horizon + warm sun glow | Smooth vertical gradient, zero texture noise |
| **Clouds** | Soft upper-sky motion cues | White `#FFFFFF` + pale blue-gray underside `#D6E8F5` | Rounded cartoon puffs, soft opacity (`0.94`), zero hard outlines |
| **Distant Mountains** | Atmospheric horizon silhouettes | `#B8D4D5`, `#A7C7CE`, `#8FB4BB` | Very low contrast, smooth periodic rounded peaks, zero fine detail |
| **Far Background Hills** | Mid-far countryside depth | `#B2CE94`, `#99BC79`, `#87AC6C` | Soft rolling curves, muted pastel greens |
| **Near Background Hills** | Closer rolling landscape | `#83AE57`, `#6F9C48`, `#5C873D` | Richer greens, clearly distinct from playable terrain silhouette |
| **Background Vegetation** | Stylized depth landmarks | Trees `#3B782D/#559D36/#79B943`, trunks `#7D5130`; bushes `#366E2B/#559D36` | Unified outer cartoon silhouette (no interior Venn overlap lines), soft tint |
| **Playable Terrain (Phase 4)** | Authoritative driving surface | Grass `#79B943/#559D36/#34732B`, soil `#B37B48/#805332` | Crisp top grass border & warm rich brown dirt clearly distinct from background hills |
| **Terrain Decorations** | Micro ground polish | Grass clusters, yellow/white/pink wildflowers, gray stones | Low-profile, subtle scale (`0.48–0.82`), never obscures vehicle wheels |

---

## 2. Sprite Import & Atlas Rules

- **Pixels Per Unit:** `100` PPU across all environment sprites.
- **Pivots:**
  - Sky & Clouds: Center `(0.5, 0.5)`.
  - Seamless Ridge Tiles (`DistantMountains`, `FarHills`, `NearHills`): Bottom-center `(0.5, 0.0)`.
  - Trees, Bushes & Terrain Decorations: Bottom-center `(0.5, 0.0)` so ground placement and wind-sway rotation pivot cleanly at the trunk/stem base.
- **Wrap Modes:** `Repeat` U / `Clamp` V for repeating tiles; `Clamp` for non-repeating clouds, sky, trees, bushes, and decorations.
- **Atlas Caution:** Small non-repeating assets (clouds, trees, bushes, flowers, stones) are candidates for a Phase 15 `SpriteAtlas`; never pack repeating horizontal tiles into an atlas if tiling wrap modes are used.
- **Mobile Compression:** Android & iOS platform overrides configured to **ASTC 6×6** (`textureFormat: 50`), mipmaps disabled, runtime max sizes capped (`1024` for tiles/sky, `512` for clouds/trees, `256`/`128` for bushes/decorations).
