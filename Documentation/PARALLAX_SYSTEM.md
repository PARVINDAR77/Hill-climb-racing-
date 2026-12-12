# Multilayer Parallax & Endless Background Tiling — Hill Climb Race

**Primary Scripts:** `ParallaxLayer.cs`, `BackgroundTileRepeater.cs`, `ParallaxController.cs`, `CloudController.cs`  
**Default Config:** `Assets/_Game/ScriptableObjects/Environments/Environment_Countryside_Default.asset`

---

## 1. Consistent Parallax Factor Convention

Across all Phase 5 scripts and documentation:
- **`factor = 0.00`:** Layer appears **stationary on screen** (moves `100%` with the camera, e.g., Sky).
- **`factor = 1.00`:** Layer is **fixed in world space** (moves `0%` with the camera, e.g., Playable Terrain).

Given camera position $C$ and reference anchor $R$:

$$\text{LayerWorldPos} = R + \text{Offset} + (1 - \text{factor}) \cdot (C - R)$$

Because every update computes directly from total camera displacement $(C - R)$ rather than adding incremental per-frame deltas, **zero positional drift can accumulate** even across multi-hour runs, high-speed driving, reversing, or resets.

---

## 2. Countryside Parallax Depth Stack

| Layer | Horizontal Factor | Vertical Factor | Sorting Layer / Order | Depth Z | Implementation |
|---|---:|---:|---|---:|---|
| **Sky** | `0.00` | `0.00` | `Sky (100001)` / `0` | `10.0` | Full-viewport auto-scaled gradient sprite |
| **Clouds** | `0.05` | `0.02` | `Clouds (100002)` / `0..3` | `8.0` | `CloudController` (7 pooled drifting clouds, seamless symmetric wrap) |
| **Distant Mountains** | `0.15` | `0.05` | `FarBackground (100003)` / `0` | `6.0` | `BackgroundTileRepeater` (`2048×1024` seamless ridge tile, `1.25×` scale) |
| **Far Hills** | `0.25` | `0.10` | `FarBackground (100003)` / `10` | `4.5` | `BackgroundTileRepeater` (`2048×1024` seamless green hill tile, `1.15×` scale) |
| **Near Hills** | `0.40` | `0.20` | `NearBackground (100004)` / `0` | `3.0` | `BackgroundTileRepeater` (`2048×1024` seamless richer hill tile, `1.05×` scale) |
| **Background Vegetation** | `0.60` | `0.30` | `Environment (100005)` / `1..5` | `2.0` | `VegetationController` (pooled deterministic trees & bushes + shared wind sway) |
| **Playable Terrain** | `1.00` | `1.00` | `Terrain (100006)` / `0..1` | `0.2 / 0.1` | Phase 4 `TerrainChunk` (Opaque Soil + Transparent Grass) |
| **Terrain Decorations** | `1.00` | `1.00` | `Terrain (100006)` / `5` | `0.05` | `TerrainDecorationSpawner` (grass tufts, flowers, stones) |
| **Vehicle & Driver** | `1.00` | `1.00` | `Vehicle (100008)` / `Driver (100009)` | `0.0` | Phase 3 `Vehicle_Jeep.prefab` |

> **URP Depth Occlusion Note:** Because Phase 4's `SoilMesh` is Opaque (`Queue 2000`, `ZWrite On`) at `Z = 0.2`, every background layer placed at `Z = 2.0..10.0` is cleanly occluded beneath the ground contour by hardware depth testing with zero sorting artifacts.

---

## 3. Endless Tile Coverage & Recycling (`BackgroundTileRepeater.cs`)

Each update computes the exact inclusive integer tile window `[minIndex .. maxIndex]` from live `(cameraWorldX, layerWorldOriginX, tileWorldWidth, orthographicSize * aspect, margin)`:
- Automatically adds or recycles pooled `SpriteRenderer` tiles to cover `100%` of the viewport at any zoom (`4.5 .. 7.5`), aspect ratio (`4:3` to `21:9`), forward movement, reverse movement (`-X`), or reset teleport.
- Applies a `0.02`-unit overlap (`tileWorldWidth = spriteWidth * scale - 0.02`) to eliminate sub-pixel hairlines between adjacent sprites without visibly distorting artwork.
- Never non-uniformly stretches mountain or hill tiles (strict uniform scaling only).
