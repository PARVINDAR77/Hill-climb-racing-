# Terrain Rendering & Artwork — Hill Climb Race

**Primary Scripts:** `TerrainMeshBuilder.cs`, `GrassMeshBuilder.cs`, `TerrainChunk.cs`  
**Materials:** `MAT_Countryside_Soil.mat`, `MAT_Countryside_Grass.mat`  
**Textures:** `TEX_TER_Countryside_Soil.png`, `TEX_TER_Countryside_Grass.png`

---

## 1. Soil Mesh Construction (`TerrainMeshBuilder.cs`)

- **Geometry:** Triangle strip of `pointCount * 2` vertices (`322` vertices, `320` triangles per `40`-unit chunk at `0.25` spacing).
  - Top row: authoritative local surface samples `(p.x, p.y, 0)`.
  - Bottom row: `(p.x, p.y - groundDepth, 0)` (`20` world units deep, matching across adjacent chunk seams with zero step discontinuity).
  - Winding: Clockwise (`topL, topR, botL` and `topR, botR, botL`) — front-facing toward the 2D orthographic camera looking along `+Z`.
- **Seamless World-Space UVs:**
  - `uIntegerOrigin = Math.Floor(chunkStartX * tileX)`
  - `u = (float)((worldX * tileX) - uIntegerOrigin)`
  - `v = (y - baseHeight) * tileY`
  - Preserves exact fractional UV phase across every chunk seam while keeping float precision sharp even beyond `10,000+` meters.
- **Layer & Depth:** Rendered on `SoilMesh` child at `localPosition.z = 0.2f`, `SortingLayer = Terrain (100006)`, `sortingOrder = 0`, shadows/lightprobes disabled.

---

## 2. Grass Surface Strip (`GrassMeshBuilder.cs`)

- **Geometry:** Dedicated normal-aligned triangle strip (`322` vertices, `320` triangles per chunk) following the exact same authoritative surface samples.
- **Boundary-Exact Normals:** Uses `adjacentStartLocal` and `adjacentEndLocal` ghost samples at `i = 0` and `i = pointCount - 1` so endpoint vertex normals match neighboring chunks bit-for-bit, preventing wedge cracks at curved chunk seams.
- **Clamped Miter Protection:** Bisector normal scaling is clamped to `[1.0, 1.45]` (`MinMiterCosine = 0.55`), keeping visual thickness steady across slopes up to `40°` while preventing miter spikes or self-intersections in tight valleys.
- **Driving Surface Alignment:** Top edge sits `+grassTopOffset (0.03)` above the collider normal; bottom edge extends `-grassThickness (0.15)` down over the brown soil with scalloped overhanging grass alpha so vehicle tires visually sit right on the lush top turf without floating or sinking.
- **Layer & Depth:** Rendered on `GrassSurface` child at `localPosition.z = 0.1f`, `SortingLayer = Terrain (100006)`, `sortingOrder = 1`, cleanly behind `Vehicle` (`100008`, `Z = 0`).

---

## 3. Original Countryside Textures & URP Materials (Provisional Art Status)

All Phase 4 terrain artwork is **100% original procedural cartoon vector/raster art** authored specifically for this project (no commercial/third-party textures). Both textures are marked **Provisional Original Art** (visually verified, suitable for gameplay development and tuning; replaceable by hand-painted art in future polish passes without code changes).

| Asset | Path | Resolution / Format | Wrap / Compression | Shader & Queue | Palette |
|---|---|---|---|---|---|
| Soil Texture | `Assets/_Game/Art/Terrain/Countryside/Soil/TEX_TER_Countryside_Soil.png` | `512×512` RGBA PNG | `Repeat` U & V, Bilinear, Mipmaps Off, ASTC 6×6 mobile | — | `#B37B48` upper, `#9B683E` mid, `#805332` deep, `#704C32` stones |
| Grass Texture | `Assets/_Game/Art/Terrain/Countryside/Grass/TEX_TER_Countryside_Grass.png` | `512×128` RGBA PNG (alpha scalloped overhang) | `Repeat` U / `Clamp` V, Bilinear, Mipmaps Off, ASTC 6×6 mobile | — | `#79B943` bright top, `#559D36` main body, `#34732B` overhanging dark edge |
| Soil Material | `Assets/_Game/Materials/Terrain/MAT_Countryside_Soil.mat` | Unity Material | — | `Universal Render Pipeline/Unlit` (Opaque, `_Cull: 0`, `_ZWrite: 1`) | Tint `(1,1,1,1)` |
| Grass Material | `Assets/_Game/Materials/Terrain/MAT_Countryside_Grass.mat` | Unity Material | — | `Universal Render Pipeline/Unlit` (Transparent, Queue `3000`, `_Cull: 0`, `_ZWrite: 0`) | Tint `(1,1,1,1)` |

---

## 4. Native Mesh Lifecycle & Memory Safety

- Each `TerrainChunk` allocates two `Mesh` objects (`TerrainSoilMesh`, `TerrainGrassMesh`) marked `MarkDynamic()`, reuses `TerrainMeshBuffers` arrays across every chunk recycle, skips triangle index uploads when topology is unchanged (`GetIndexCount(0)` check — zero GC allocation), and destroys both meshes in `TerrainChunk.OnDestroy()` (`Destroy` in Play Mode, `DestroyImmediate` in EditMode) so no native Unity objects leak.
