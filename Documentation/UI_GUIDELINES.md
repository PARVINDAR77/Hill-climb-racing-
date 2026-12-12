# UI Guidelines — Hill Climb Race

**Status:** Phase 2 Implemented (`StartupCanvas`, `SplashScreen`, `LoadingScreen`, `SafeAreaController`, `ScreenTransitionController`); Phases 3–5 Gameplay Controls & Camera Framing Implemented (`GameplayCanvas` pedals, Reset button, dev telemetry overlays, `vehicleViewportY = 0.45` pedal clearance — see [SCREEN_COMPATIBILITY.md](SCREEN_COMPATIBILITY.md)); Gameplay HUD & Menus Planned (Phases 8–11)

---

## 1. Canvas & Responsive Scaling Standard

All UI Canvases in `MainMenu`, `Gameplay`, and future `Loading` overlays must follow this baseline:

- **UI Framework:** Unity UI (`com.unity.ugui` `2.6.0`) + bundled TextMeshPro (`TMPro`).
- **Canvas Scaler:**
  - `UI Scale Mode`: `Scale With Screen Size`
  - `Reference Resolution`: `1920 × 1080` (matches `GameConfig.ReferenceResolution`)
  - `Screen Match Mode`: `Match Width Or Height`
  - `Match`: `0.5` (balanced scaling across 16:9 phones, 19.5:9 / 21:9 ultrawide phones, and 4:3 tablets)
- **Single EventSystem Rule:** At most one active `EventSystem` (configured with `InputSystemUIInputModule` for `com.unity.inputsystem`) may exist in any active scene; never persist duplicate `EventSystem` objects across scenes.

---

## 2. Mobile Safe-Area & Aspect Ratio Handling

- `androidRenderOutsideSafeArea` is enabled (`1`) so sky, parallax, and terrain fill edge-to-edge behind display cutouts and rounded corners.
- Every interactive HUD and Menu root panel must live inside a dedicated `SafeAreaContainer` child `RectTransform` (`Assets/_Game/Scripts/UI/Loading/SafeAreaController.cs` — **Implemented in Phase 2**) that converts `Screen.safeArea` to normalized `anchorMin` / `anchorMax` strictly on startup and screen-metric/orientation changes (zero per-frame rebuilds).
- **Target Aspect Ratios (Configured in Phase 2 `StartupCanvas` & Phase 5 `GameplayCameraController` + `GameplayCanvas`; Visual Editor/Device QA Pending — see [SCREEN_COMPATIBILITY.md](SCREEN_COMPATIBILITY.md)):**
  - `1024 × 768` (`4:3` tablet)
  - `1280 × 720` & `1920 × 1080` (`16:9` standard landscape)
  - `2560 × 1600` (`16:10` tablet)
  - `2340 × 1080`, `2400 × 1080`, & `2520 × 1080` (`19.5:9` / `20:9` / `21:9` notched ultrawide mobile)
- **Gameplay Camera vs. Pedal Clearance (Phase 5):** `CameraConfig.vehicleViewportY = 0.45` positions the vehicle comfortably above the bottom `~22%` touch pedal zone, while `GameplayCameraController` keeps the vehicle within `vehicleViewportX = 0.30` (on the left third) so oncoming slopes and landings remain unobstructed between the left Brake and right Gas pedals.

---

## 3. Touch Ergonomics & Gameplay HUD Layout (Planned — Phase 8)

- **Minimum Touch Target:** `120 × 120` reference pixels (`>= 48 dp` physical equivalent) for all buttons; pedal hitboxes enlarged to `~280 × 220` reference pixels in bottom-left and bottom-right corners for effortless thumb hold without obscuring the vehicle.
- **Gameplay HUD Zones:**
  - **Bottom-Right:** Gas Pedal (press-and-hold, supports multitouch).
  - **Bottom-Left:** Brake / Reverse Pedal (press-and-hold, supports multitouch).
  - **Top-Left:** Fuel gauge bar (with low-fuel warning pulse), Coin counter, Distance meter (`m` + best distance indicator).
  - **Top-Right:** Pause button.
  - **Bottom-Center (Compact):** Analog/digital RPM & Boost gauges (kept low-profile so terrain ahead remains unobscured).
  - **Center-Top (Transient):** Non-blocking stunt toast banners (`+1000 AIR TIME`, `+1000 FLIP`).

---

## 4. UI Performance & Visual Consistency Rules

- Split static UI backgrounds and frequently changing HUD elements (fuel slider, distance counter, RPM needle) onto separate child `Canvas` components to prevent full-canvas geometry rebuilds every frame.
- Disable `Raycast Target` on all non-interactive `Image` and `TMP_Text` elements.
- Avoid per-frame string allocations (`"123 m"`) where possible; update text only when integer distance or coin totals actually change.
- Use 9-sliced sprites for panels/buttons and keep consistent visual hierarchy (primary CTA green/yellow, secondary blue/neutral, warning/cancel red).
