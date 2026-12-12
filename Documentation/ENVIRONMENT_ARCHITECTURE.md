# Environment Architecture — Hill Climb Race

**Primary Prefab:** `Assets/_Game/Prefabs/Environments/Environment_Countryside.prefab`  
**Default Config:** `Assets/_Game/ScriptableObjects/Environments/Environment_Countryside_Default.asset`  
**Controller:** `EnvironmentController.cs`

---

## 1. Reusable `Environment_Countryside.prefab` Hierarchy

```text
Environment_Countryside (EnvironmentController, ParallaxController)
├── Sky (SpriteRenderer: SPR_ENV_Countryside_SkyGradient, Z=10, Sorting: Sky/0)
├── Clouds (ParallaxLayer [0.05, 0.02], CloudController, Z=8)
├── DistantMountains (ParallaxLayer [0.15, 0.05], BackgroundTileRepeater, Z=6)
├── FarHills (ParallaxLayer [0.25, 0.10], BackgroundTileRepeater, Z=4.5)
├── NearHills (ParallaxLayer [0.40, 0.20], BackgroundTileRepeater, Z=3)
├── BackgroundVegetation (ParallaxLayer [0.60, 0.30], EnvironmentObjectPool, VegetationController, Z=2)
└── TerrainDecorations (EnvironmentObjectPool, TerrainDecorationSpawner, Z=0)
```

All decorative environment GameObjects contain **zero `Collider2D` or `Rigidbody2D` components** so they never interfere with vehicle physics.

---

## 2. Subsystems & Responsibilities

- **`EnvironmentController`:** Validates `EnvironmentConfig`, applies fallback camera sky color, initializes all subsystems once, subscribes to `GameplayCameraController.CameraUpdated` for zero-lag lockstep updates, and coordinates clean `ResetEnvironment(...)` without creating duplicate instances.
- **`CloudController`:** Pools 7 clouds cycling across 4 cartoon cloud variations, applies slow deterministic horizontal drift (`cloudDriftSpeed = 0.45`) plus `0.05 / 0.02` parallax, and wraps seamlessly around live camera bounds without particle systems.
- **`VegetationController`:** Deterministically places pooled cartoon trees (Large/Medium/Small) and bushes (2 variants) along a smooth decorative background hill contour (`0.60 / 0.30` parallax, completely independent of physical terrain height) and drives subtle shared breeze sway (`±2.2°`) in a single loop with zero per-tree `Update()` scripts.
- **`TerrainDecorationSpawner`:** Synchronizes with `TerrainGenerator.ActiveChunks` and `ITerrainQueryService` to place deterministic grass clusters, flowers, and stones directly onto active terrain chunks (skipping immediate spawn `|x| < 3` and slopes steeper than `28°`), aligning rotation to terrain slope, swaying grass/flowers subtly while keeping stones rigid, and recycling objects immediately when their parent chunk recycles.
- **`EnvironmentObjectPool`:** Shared reusable `SpriteRenderer` pool capping retained inactive instances (`maxRetainedCount = 96`) to bound memory across endless runs.

---

## 3. Multi-Environment Extensibility (Future Phases 10 & 13)

`EnvironmentConfig` encapsulates all biome visuals, colors, parallax speeds, animation parameters, and decoration sprites. Future biomes (Desert, Arctic/Snow, Forest, Highway, Moon, Beach, Cave) only require authoring a new `EnvironmentConfig` asset + biome sprite set while reusing the exact same `EnvironmentController`, `ParallaxController`, `BackgroundTileRepeater`, `CloudController`, `VegetationController`, and `TerrainDecorationSpawner` stack.
