# Terrain Streaming, Object Pooling & Query API — Hill Climb Race

**Primary Scripts:** `TerrainGenerator.cs`, `TerrainStreamingController.cs`, `TerrainChunkPool.cs`, `TerrainQueryService.cs`, `GameplayTerrainBootstrap.cs`

---

## 1. Dynamic Chunk Streaming (`TerrainStreamingController.cs`)

Streaming tracks the **authoritative physical vehicle transform** (not camera position alone) and computes the required chunk window each frame:

```text
requiredAheadDist  = max(minChunksAhead * chunkLength, cameraHalfWidth + generationBufferDistance + forwardVelocity * 1.25s)
requiredBehindDist = max(minChunksBehind * chunkLength, cameraHalfWidth + generationBufferDistance + reverseVelocity * 1.25s)
activeWindow       = [minChunk .. maxChunk]
```

### Key Guarantees
- **No Pop-In or Missing Collision:** Urgent chunks within `|chunkIndex - playerChunk| <= 2` generate immediately; distant look-ahead chunks respect `maxChunksPerFrame (2)` to smooth main-thread workload.
- **Phase 5 Dynamic Camera & Ultrawide Coordination:** `TerrainStreamingController` accepts an optional `GameplayCameraController` reference so `ComputeCameraHalfWidth()` accounts for both the active orthographic width AND `MaxConfiguredOrthographicSize (7.5)` + `MaxConfiguredLookAhead (5.0)` across ultrawide displays (`21:9`, `20:9`). Dynamic high-speed zoom-out and airborne zoom-out therefore never expose unloaded terrain edges.
- **Full Reverse Driving Support:** Negative chunk indices (`-1`, `-2`, …) are supported natively via `Math.Floor(worldX / chunkLength)`. Reversing back across previously recycled terrain deterministically regenerates identical chunks.
- **Safe Recycling Guard:** A chunk is NEVER recycled while inside `[minChunk .. maxChunk]` OR within `±1` chunk of the player's current chunk.
- **Zero Per-Frame Container Allocations:** Uses preallocated `recycleScratch` and `missingScratch` lists (`capacity = 16`).

---

## 2. Object Pooling (`TerrainChunkPool.cs`)

| Pool Setting | Default Value | Behavior |
|---|---:|---|
| `poolPrewarmCount` | `9` | Instantiated and cached under `InactiveChunks` during `TerrainGenerator.Initialize` |
| Baseline Active Window | `8` (`2 behind + 1 current + 5 ahead`) | Bounded active count during normal forward/reverse driving (`~8–11` chunks including speed look-ahead) |
| `maxPooledChunks` | `16` | Excess inactive chunks returned after extreme speed bursts are destroyed cleanly (with native `Mesh` disposal) |
| Continuity Priority | Never fails | If a sudden burst needs more chunks than currently pooled, the pool expands safely rather than leaving a terrain gap |
| Ownership Safety | Guaranteed unique | `activeSet` and `inactiveSet` prevent duplicate release or duplicate active chunk indices |

---

## 3. Terrain Query API (`ITerrainQueryService` / `TerrainQueryService.cs`)

All queries accept **logical world X coordinates** (`ToLogicalWorldX` / `ToUnityLocalX` conversion helpers are included for future floating-origin shifts):

| Method | Behavior |
|---|---|
| `TryGetHeightAtX(worldX, out height, allowUnloadedFallback)` | Returns exact interpolated height from the active `TerrainChunk` line segment (matching `EdgeCollider2D` 1:1); if unloaded and `allowUnloadedFallback == true`, interpolates the exact same `0.25`-unit deterministic sample grid. |
| `TryGetSurfaceNormalAtX(worldX, out normal, allowUnloadedFallback)` | Unit upward normal perpendicular to the authoritative terrain segment. |
| `TryGetSlopeAtX(worldX, out slope, allowUnloadedFallback)` | Segment rise/run (`dy / dx`). |
| `TryGetSurfaceSampleAtX(worldX, out TerrainSurfaceSample, allowUnloadedFallback)` | Single-call composite returning validity, `FromActiveChunk`, `ChunkIndex`, `Height`, `Slope`, `SlopeDegrees`, `Normal`, and `SurfacePosition`. |
| `GetChunkIndexAtX(worldX)` | Deterministic floor division chunk index (supports negative X). |
| `IsTerrainReadyAtX(worldX)` | Returns `true` strictly when the chunk covering `worldX` is built and active. |
| `GetSurfacePosition(worldX, verticalOffset, allowUnloadedFallback)` | Convenience 2D world point offset vertically above ground. |
| `IsSlopeSuitableForPlacement(worldX, maxSlopeDegrees, allowUnloadedFallback)` | Phase 6 collectible/prop placement readiness helper verifying slope suitability without placing collectibles yet. |

---

## 4. Vehicle Spawn & Run Restart (`GameplayTerrainBootstrap.cs`)

- **Safe Spawn:** Synchronously generates `[-2 .. +5]` chunks first, queries terrain heights under `spawnX`, `spawnX + FrontWheelAnchorOffset.x`, and `spawnX + RearWheelAnchorOffset.x`, and sets `VehicleSpawnPoint.position.y = maxGroundY + maxWheelBottomReach + 0.18f` before calling `VehicleSpawner.SpawnVehicle()`. Immediately snaps `GameplayCameraController` (or fallback `DevelopmentFollowCamera`) and initializes `EnvironmentController` on the exact spawn frame so there is zero startup camera whip or background pop-in.
- **Restart (`R` Key or UI Reset Button):** `VehicleResetController` invokes `GameplayTerrainBootstrap.ResetRun(newSeed: null)` — clears input, resets terrain streaming (preserving active seed unless an explicit new seed is passed for dev testing), synchronously ensures starting terrain is ready, updates spawn transform, respawns a single clean `Vehicle_Jeep`, snaps `GameplayCameraController` immediately to the respawn framing, and resets `EnvironmentController` parallax anchors and pooled terrain decorations without re-running `Bootstrap` splash/loading.
