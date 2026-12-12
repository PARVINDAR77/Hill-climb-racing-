# Game Loading Screen — Hill Climb Race

**Status:** Implemented in Phase 2  
**Prefabs:** `Assets/_Game/Prefabs/UI/LoadingScreen.prefab`, `Assets/_Game/Prefabs/UI/LoadingVehicle.prefab`  
**Scene Instance:** `Bootstrap.unity` → `StartupCanvas/LoadingScreen`  
**Primary Controller:** `Assets/_Game/Scripts/UI/Loading/LoadingScreenController.cs`

---

## 1. Visual Composition & 14 Independent Layers

The loading screen is built from 14 independent UI layers (not a flattened image) so parallax scrolling, vehicle suspension bounce, wheel rotation, and multi-aspect responsive framing work cleanly without black borders or stretching:

| Layer | Hierarchy Node | Art Asset | Behaviour |
|---|---|---|---|
| 1 | `BackgroundLayers/Sky` | `SPR_BG_Loading_Sky.png` | Oversized full-screen stretch gradient backdrop (prevents black borders on any aspect ratio) |
| 2 | `BackgroundLayers/Sun` | `SPR_BG_Loading_Sun.png` | Upper-right glowing cartoon sun with slow continuous rotation (`4 deg/s`) |
| 3 | `BackgroundLayers/FarClouds/Cloud_1..4` | `SPR_BG_Loading_CloudA/B.png` | 4 drifting clouds with staggered speeds and seamless horizontal wrap-around |
| 4 | `BackgroundLayers/FarMountains/FarMountains_A..B` | `SPR_BG_Loading_FarMountains.png` | Dual seamless-X tiles (`2400 px` each = `4800 px` span), parallax `0.35×` |
| 5 | `BackgroundLayers/NearMountains/NearMountains_A..B` | `SPR_BG_Loading_NearMountains.png` | Dual seamless-X tiles, parallax `0.75×` |
| 6 | `BackgroundLayers/NearHills/NearHills_A..B` | `SPR_BG_Loading_NearHills.png` | Dual seamless-X rolling green hills, parallax `1.4×` |
| 7 | `BackgroundLayers/TreesAndBushes/Tree_1..4, Bush_1..3` | `SPR_BG_Loading_Tree/Bush.png` | Scrolling mid-ground trees & bushes wrapping cleanly across viewport |
| 8 | `BackgroundLayers/Terrain/Terrain_A..B` | `SPR_BG_Loading_Terrain.png` | Dual seamless brown pebbled dirt strips extending past bottom screen edge |
| 9 | `BackgroundLayers/Grass/Grass_A..B` | `SPR_BG_Loading_GrassStrip.png` | Dual seamless green scalloped grass cap along top edge of dirt (`180 px/s`) |
| 10 | `VehiclePresentation/Shadow` | `SPR_VEH_Loading_Shadow.png` | Soft elliptical ground shadow scaling inversely with chassis bounce |
| 11 | `VehiclePresentation/*` | Separated Jeep body, Front/Rear wheels, Front/Rear suspension struts, Driver torso, Driver head, 3 exhaust puffs | Visual-only presentation rig (zero `Rigidbody2D` physics in Phase 2); wheels rotate at exact ground-matched angular velocity |
| 12 | `ForegroundDecoration/ForegroundTuft_1..2` | `SPR_BG_Loading_ForegroundTuft.png` | Fast foreground grass tufts (`1.25×` ground speed) framing bottom corners |
| 13 | `SafeArea/GameLogo` | `SPR_UI_GameLogo.png` | Top-center original "HILL CLIMB RACE" emblem with smooth entrance fade + scale settle |
| 14 | `SafeArea/LoadingDock/*` & `SafeArea/VersionText` & `ErrorPanel` | `SPR_UI_ProgressBar_Frame/Fill.png` + TextMeshPro | Safe-area-respecting status label, filled progress bar, percentage text, rotating gameplay tips, version label, and recoverable error modal |

---

## 2. Separated Vehicle Presentation (`LoadingVehicle.prefab`)

```text
VehiclePresentation (LoadingVehicleAnimator)
├── Shadow
├── DriverBody
├── DriverHead
├── VehicleBody
├── RearSuspension
├── FrontSuspension
├── RearWheel
├── FrontWheel
└── Exhaust
    ├── ExhaustPuff_0
    ├── ExhaustPuff_1
    └── ExhaustPuff_2
```

### Synchronization Between Ground & Wheels
- `LoadingVehicleAnimator.Configure(LoadingScreenConfig)` computes wheel rotation speed directly from `config.GroundScrollSpeed` and `config.WheelVisualRadiusPixels`:
  - $\omega_{\text{deg/s}} = \frac{v_{\text{ground}}}{r_{\text{wheel}}} \cdot \frac{180}{\pi}$
- With default `GroundScrollSpeed = 180 px/s` and `WheelVisualRadiusPixels = 62 px`, wheels rotate clockwise at `~166.3 deg/s`, matching the scrolling grass strip speed without unrealistic sliding.
- Chassis bounces gently via a two-harmonic sine wave (`vehicleAnimationSpeed = 2.6`, `vehicleBounceAmplitude = 6.5 px`), suspension coil-overs stretch/compress proportionally, driver body & head lag slightly behind the chassis for cartoon inertia, and 3 pre-allocated exhaust puff images cycle cleanly with zero heap allocation.

---

## 3. Responsive Multi-Aspect Layout & Safe Area

- **Canvas:** `StartupCanvas` (`Screen Space Overlay`, `CanvasScaler`: `Scale With Screen Size`, `1920 × 1080`, `Match Width Or Height = 0.5`).
- **Safe Area:** `SafeArea` (`SafeAreaController`) reads `Screen.safeArea` and updates normalized `anchorMin`/`anchorMax` only when screen dimensions, orientation, or `Screen.safeArea` change — zero per-frame layout rebuilds.
- **Background Full-Bleed:** Background layers (`Sky`, `Mountains`, `Hills`, `Terrain`, `Grass`, `ForegroundDecoration`) intentionally live outside `SafeArea` with `4800 px` combined tile width so ultrawide (`2340×1080`, `2400×1080`) and tall (`1024×768`, `2560×1600`) devices show zero black borders while essential UI (`GameLogo`, `ProgressBar`, `ProgressPercentage`, `GameplayTip`, `VersionText`) stays comfortably inside the safe area.

---

## 4. Gameplay Tips (Planned-Feature Transparency)

`LoadingTipsController` rotates through 8 configurable `GameplayTipEntry` records stored in `LoadingScreenConfig.asset` (`tipDisplayDuration = 3.5 s`, smooth `0.25 s` fade transitions). Each entry includes:
- `localizationKey` (ready for future localization without installing localization packages in Phase 2)
- `defaultText`
- `refersToPlannedFeature = true` (explicitly marking tips describing Phase 3–11 mechanics such as gas/brake physics, fuel, coins, tires, suspension, and driver head protection as planned gameplay features).
