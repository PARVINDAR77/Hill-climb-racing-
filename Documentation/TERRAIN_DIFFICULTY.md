# Terrain Difficulty Progression & Segment Patterns — Hill Climb Race

**Primary Scripts:** `TerrainDifficultyController.cs`, `TerrainHeightGenerator.cs`, `TerrainConfig.cs`  
**Default Asset:** `Assets/_Game/ScriptableObjects/Stages/Terrain_Countryside_Default.asset`

---

## 1. Distance-Based Difficulty Tiers

Difficulty is evaluated purely from absolute logical distance `|worldX| / worldUnitsPerMeter`, never from vehicle speed, frame rate, or chunk generation order. Progression follows configurable `AnimationCurve` assets (`difficultyProgressionCurve`, `amplitudeProgressionCurve`, `frequencyProgressionCurve`, `maxSlopeProgressionCurve`) and plateaus cleanly at `maxDifficultyDistanceMeters = 1800 m` so long runs never generate physically invalid terrain.

| Distance Band | Tier | Difficulty (`0..1`) | Typical Amplitude | Typical Wavelength | Max Slope Envelope | Allowed Segment Patterns |
|---|---|---:|---:|---:|---:|---|
| `0–100 m` | **Beginner** | `0.00 – 0.14` | `1.5 – 2.4 u` | `24 – 22 u` | `15° – 19°` | Flat start (`0–20 m`), Gentle rolling hills, mild Valleys, light Small bumps |
| `100–300 m` | **Easy** | `0.14 – 0.34` | `2.4 – 3.7 u` | `22 – 20 u` | `19° – 25°` | Gentle rolling, Medium hills, Valleys, Small bumps, occasional Jump opportunities, Recovery |
| `300–700 m` | **Medium** | `0.34 – 0.64` | `3.7 – 5.7 u` | `20 – 16 u` | `25° – 32°` | Medium hills, Steep hills, deeper Valleys, Small bumps, Jump opportunities, periodic Recovery |
| `700–1500 m` | **Hard** | `0.64 – 0.94` | `5.7 – 7.6 u` | `16 – 13 u` | `32° – 39°` | Steep hills, Medium hills, Valleys, Small bumps, Jump opportunities, periodic Recovery |
| `1500 m+` | **Advanced** | `0.94 – 1.00` (plateau) | `7.6 – 8.0 u` | `13 – 12 u` | `39° – 40°` | Full varied mix plateaued within vehicle-safe curvature (`<= 0.22`) and periodic Recovery |

---

## 2. Supported Segment Pattern Types (`TerrainSegmentType`)

Every `32`-unit macro-segment smoothly crossfades into its neighbors over an `8`-unit quintic transition window (`macroSegmentBlendWidth`), eliminating discontinuities at segment boundaries:

1. **Flat:** Safe start (`[-20 .. +20]` units around `x = 0`) and low-amplitude breathers.
2. **GentleRollingHills:** Wide wavelengths, smooth crests, low bump intensity.
3. **MediumHills:** Balanced elevation changes with sustained climbing stretches.
4. **SteepHills:** Amplified climbs up to the current distance's slope budget.
5. **Valley:** Smooth `sin²`-enveloped dip with controlled bottom curvature (`radius >= ~4.55 u`) so the Jeep chassis never bottoms out or wedges.
6. **SmallBumps:** Elevated secondary-frequency suspension ripples with moderate macro hills.
7. **JumpOpportunity:** Asymmetric smooth takeoff ramp (`localT = 0..0.45`) with a forgiving catch slope (`0.45..1.0`) and no mandatory lethal chasms in Phase 4.
8. **Recovery:** Periodic lower-amplitude, wider-wavelength relief window every `260 m` (duration `36 m`, amplitude scaled toward `0.38×`, slope pulled back toward `15°`) so difficult runs maintain engaging pacing.

---

## 3. Vehicle Playability Note

`advancedMaxSlopeDegrees (40°)` is an upper generation constraint, **not** a guarantee that an un-upgraded starter Jeep can climb every generated steep hill effortlessly. Curvature (`maxCurvature = 0.22`), wheelbase (`1.90 u`), and wheel radius (`0.38 u`) are jointly respected so every valley and crest remains physically smooth and snag-free while leaving meaningful climbing progression for Phase 11 Engine/Tire/4WD upgrades.
