# Terrain Generation Algorithm & Seed System — Hill Climb Race

**Primary Scripts:** `TerrainConfig.cs`, `TerrainHeightGenerator.cs`, `TerrainDifficultyController.cs`  
**Default Asset:** `Assets/_Game/ScriptableObjects/Stages/Terrain_Countryside_Default.asset`

---

## 1. Deterministic Generation Strategy

The terrain generator is **100% deterministic, random-access, and chunk-order-independent**:

- **Zero Dependency on `UnityEngine.Random`:** Never reads or mutates Unity's global random state.
- **64-Bit SplitMix64 Coordinate Hash:** Lattice values `Hash01(long index, int seed, int channel)` hash `(index, seed, channel)` deterministically into `[0, 1)` mapped to `[-1, +1]`, interpolated via $C^2$-continuous quintic Hermite smoothing $6t^5 - 15t^4 + 10t^3$.
- **Integer Global Sample Indexing:** Every terrain sample inside chunk `chunkIndex` at local step `i` evaluates:
  ```text
  globalSampleIndex = (long)chunkIndex * stepsPerChunk + i
  worldX            = globalSampleIndex * exactStep
  ```
  Because chunk `N`'s final sample and chunk `N + 1`'s first sample share the **exact same `long globalSampleIndex`**, they produce bit-identical `worldX` and `height` values regardless of distance or generation order.

---

## 2. Height Synthesis Pipeline

For any global `worldX`:

1. **Safe Starting Zone (`|worldX| <= safeStartingDistance = 20`):**
   - Evaluates strictly to `baseHeight (0.0)` inside the safe pad, then blends smoothly from `0 → 1` over `startTransitionLength (20)` units using quintic SmoothStep.
   - Symmetric around `x = 0` so there is never a cliff or seam behind the vehicle when reversing at spawn.
2. **Difficulty Lookup (`TerrainDifficultyController.Evaluate(worldX)`):**
   - Computes local `HillAmplitude`, `HillWavelength`, `SmallBumpAmplitude`, `MaxSlopeTangent`, `MaxCurvature`, and `RecoveryFactor` from `|worldX|`.
3. **Analytical Slope & Curvature Bounding (`BoundAmplitude`):**
   - Each frequency layer (`macroWavelength`, `mediumWavelength`, `bumpWavelength`) clamps its amplitude analytically against both the slope budget (`slopeLimit * L / 3.6`) and the curvature budget (`curvatureLimit * L² / 10.5`), guaranteeing valleys stay wider than the Phase 3 Jeep wheelbase (`1.90` units) and wheel radius (`0.38` units).
4. **Macro Segment Pattern Modulation:**
   - World space is partitioned into `32`-unit deterministic macro-segments with `8`-unit quintic crossfades across neighbors (`Flat`, `GentleRollingHills`, `MediumHills`, `SteepHills`, `Valley`, `SmallBumps`, `JumpOpportunity`, `Recovery`).
   - `Valley` and `JumpOpportunity` use smooth bell envelopes that vanish cleanly (`0.0`) at segment edges.
5. **Multi-Frequency Countryside Blending:**
   - Combines large rolling noise + phase-drifted rolling harmonic + medium hills + small surface bumps + segment valley/jump offsets, then passes through a smooth hyperbolic ceiling (`halfRange * tanh(y / halfRange)`).
6. **5-Tap Symmetric Gaussian Curvature Filter:**
   - Final `SampleHeight(worldX)` applies a symmetric 5-tap Gaussian stencil (`weights = [0.06136, 0.24477, 0.38774, 0.24477, 0.06136]`) around `worldX` and clamps to `[MinTerrainHeight, MaxTerrainHeight]` (`[-35, +55]`).

---

## 3. Initial Configuration Baseline (`Terrain_Countryside_Default.asset`)

| Parameter | Initial Value | Purpose |
|---|---:|---|
| `defaultWorldSeed` | `12345` | Reproducible default countryside track |
| `worldUnitsPerMeter` | `1.0` | Provisional unit-to-meter ratio |
| `chunkLength` | `40` units | `160` segments (`161` points) per chunk |
| `sampleSpacing` | `0.25` units | Crisp hill curves & accurate collider fidelity |
| `safeStartingDistance` | `20` units | Flat start pad (`~38` flat units centered on `x = 0`) |
| `startTransitionLength` | `20` units | Quintic blend into opening rolling hills |
| `baseHeight` / `groundDepth` | `0` / `20` units | Deep soil skirt preventing camera bottom exposure |
| `grassThickness` / `grassTopOffset` | `0.15` / `0.03` units | Natural turf cap aligned with tire contact |
| `initialHillAmplitude` → `maxHillAmplitude` | `1.5` → `8.0` units | Progressive vertical elevation range |
| `initialHillWavelength` → `minHillWavelength` | `24` → `12` units | Gradual transition from wide gentle hills to tighter climbs |
| `initialMaxSlopeDegrees` → `advancedMaxSlopeDegrees` | `15°` → `40°` | Slope envelope (generation constraint, not guaranteed Jeep climb) |
| `maxCurvature` | `0.22` | Minimum curvature radius `~4.55` units `>> 1.90` Jeep wheelbase |
| `minChunksAhead` / `minChunksBehind` | `5` / `2` | Baseline streaming window (`8` active chunks minimum) |
| `poolPrewarmCount` / `maxPooledChunks` | `9` / `16` | Prewarmed pool with safe burst ceiling |
