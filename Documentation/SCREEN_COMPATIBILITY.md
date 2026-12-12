# Mobile Screen & Aspect-Ratio Compatibility — Hill Climb Race

**Phase:** Phase 5 — Camera & Multilayer Parallax Environment  
**Target Orientation:** Landscape Left & Landscape Right (`ProjectSettings.asset`)  
**Runtime QA Status:** Mathematical framing & tile-coverage invariants are verified by EditMode tests (`CameraSystemTests`, `ParallaxAndEnvironmentTests`); visual Editor Device Simulator & Android hardware QA remain **NOT VERIFIED** / **BLOCKED**.

---

## 1. Supported Landscape Aspect Ratios & Viewport Maths

At default orthographic size `5.5` (zooming up to `7.5`), the visible world width `2 * orthoSize * aspect` varies substantially across mobile and tablet form factors:

| Resolution | Aspect Ratio | Visible Width @ Zoom `5.5` | Visible Width @ Max Zoom `7.5` | Framing & Coverage Strategy | Visual QA Status |
|---|---|---:|---:|---|---|
| `2048 × 1536` | `4:3` (`1.333`) | `14.67 u` | `20.00 u` | Viewport-relative framing keeps vehicle near `32%` X; sky auto-fits; 2–3 parallax tiles cover width | **NOT VERIFIED** (EditMode math `PASS`) |
| `1280 × 720` | `16:9` (`1.778`) | `19.56 u` | `26.67 u` | Reference baseline composition; pedals clear inside `SafeAreaController` | **NOT VERIFIED** (EditMode math `PASS`) |
| `1920 × 1080` | `16:9` (`1.778`) | `19.56 u` | `26.67 u` | Reference `CanvasScaler` (`1920×1080`, Match `0.5`) | **NOT VERIFIED** (EditMode math `PASS`) |
| `2160 × 1080` | `18:9` (`2.000`) | `22.00 u` | `30.00 u` | Dynamic tile repeater spans extra tile automatically | **NOT VERIFIED** (EditMode math `PASS`) |
| `2340 × 1080` | `19.5:9` (`2.167`) | `23.83 u` | `32.50 u` | Full-bleed sky/parallax behind notches (`androidRenderOutsideSafeArea: 1`); UI respects `SafeArea` | **NOT VERIFIED** (EditMode math `PASS`) |
| `2400 × 1080` | `20:9` (`2.222`) | `24.44 u` | `33.33 u` | Terrain streaming incorporates max zoom `7.5` + `5.0` look-ahead -> zero chunk pop-in | **NOT VERIFIED** (EditMode math `PASS`) |
| `2560 × 1080` | `21:9` (`2.370`) | `26.07 u` | `35.56 u` | `ParallaxLayer.ComputeRequiredTileRange` + sky cover-fit guarantee zero black bars or seams | **NOT VERIFIED** (EditMode math `PASS`) |

---

## 2. Guarantees Across Every Form Factor

- **Zero Non-Uniform World Stretching:** Orthographic projection preserves exact circular wheels and undistorted terrain/hill artwork across every aspect ratio.
- **Full-Bleed Sky Coverage:** `ParallaxController.UpdateSkyCoverage` scales the gradient sprite to `1.12×` viewport height and `1.08×` viewport width at live `(orthographicSize, aspect)` so camera corners never show gaps.
- **Safe Pedal Clearance:** `vehicleViewportY = 0.45` keeps the Jeep clearly above bottom-left Brake and bottom-right Gas pedals inside `SafeAreaController`.
- **No Soil Bottom Exposure:** Phase 4 `groundDepth = 20` world units exceeds `2 * maxOrthographicSize (15.0)` even at maximum zoom `7.5`.
