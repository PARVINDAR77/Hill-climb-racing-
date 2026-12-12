# Camera System — Hill Climb Race

**Last Updated:** 2026-12-05

---

## 1. System Purpose
Provide a smooth, non-rotating 2D orthographic follow camera that frames the vehicle slightly left of center, reveals upcoming hills via velocity look-ahead, zooms out smoothly on high jumps and fast runs, clamps cleanly above underground terrain, and adapts to wide Android/iOS landscape aspect ratios.

## 2. Architecture
Although `com.unity.cinemachine` `6.6.0` is installed in the template package manifest, the project intentionally uses a lightweight custom orthographic camera pipeline (`GameplayCameraController`) in `LateUpdate` so terrain-height clamping, floating-origin snapping, and mobile zero-allocation updates stay 100% deterministic with zero Cinemachine overhead.

## 3. Script Responsibilities
- `Assets/_Game/Scripts/Camera/GameplayCameraController.cs` — Main `LateUpdate` camera driver coordinating smooth horizontal/vertical damping, zoom, non-rotating framing (`Quaternion.identity`), floating-origin `ApplyWorldOriginShift`, and instant spawn snapping.
- `Assets/_Game/Scripts/Camera/CameraLookAhead.cs` — Computes velocity-proportional horizontal and gentle vertical look-ahead offsets so upcoming crests and valleys remain visible well ahead of the vehicle.
- `Assets/_Game/Scripts/Camera/CameraZoomController.cs` — Smoothly interpolates `Camera.orthographicSize` based on horizontal speed and height above terrain (`airborne` jump zoom-out and smooth settle back to base zoom).
- `Assets/_Game/Scripts/Camera/TerrainAwareCamera.cs` — Queries `ITerrainQueryService` beneath the camera footprint to prevent the bottom frustum from dipping excessively into deep soil fill or exposing below-terrain voids.
- `Assets/_Game/Scripts/Camera/CameraTargetProvider.cs` — Binds dynamically to the spawned vehicle's `CameraTarget` transform and `Rigidbody2D`.
- `Assets/_Game/Scripts/Configuration/CameraConfig.cs` — ScriptableObject tuning asset (`Assets/_Game/ScriptableObjects/Cameras/Camera_Countryside_Default.asset`).

## 4. Dependencies
- `UnityEngine.Camera` (URP 2D orthographic), `ITerrainQueryService`, `VehicleController`, `CameraConfig`.

## 5. Scene Setup & Inspector Configuration
- Single `Main Camera` in `Gameplay.unity` (prefab: `Assets/_Game/Prefabs/Cameras/GameplayCamera.prefab`) with `GameplayCameraController`, `UniversalAdditionalCameraData`, and `AudioListener`.
- Configure base offset (`left-of-center` vehicle framing), horizontal/vertical smooth times, min/max orthographic size, speed zoom scale, jump zoom scale, and ground clearance margin in `Camera_Countryside_Default.asset`.

## 6. Integration Instructions
- `GameplayTerrainBootstrap` binds the spawned vehicle and `TerrainQueryService` to `GameplayCameraController` on run start and resets cleanly on `RestartRun()`.
- `EnvironmentController` reads camera position each frame in `LateUpdate` (after camera tracking) to update parallax layers, clouds, and background vegetation without jitter.

## 7. Testing Instructions
- EditMode: `CameraSystemTests`, `Phase5ValidationTests`.
- PlayMode: `CameraAndEnvironmentPlayModeTests`.
- Manual: Test `16:9`, `19.5:9`, and `20:9` landscape aspect ratios; launch off hills and verify smooth zoom-out, zero camera roll during flips, and clean terrain clearance.

## 8. Known Limitations
- Interactive Unity Play Mode verification of camera damping and wide-aspect framing remains `QA-001` (`NOT VERIFIED` via CLI).
