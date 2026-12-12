# Input System — Hill Climb Race

**Last Updated:** 2026-12-05

---

## 1. System Purpose
Provide responsive, zero-conflict mobile touch and desktop keyboard controls built on the New Unity Input System (`com.unity.inputsystem` `1.20.1`) and uGUI pointer events, with strict focus/pause/lifecycle input clearing and live visual pedal feedback.

## 2. Architecture
- **Polling & Resolution (`Update`) vs Consumption (`FixedUpdate`):** `VehicleInputRouter` polls all registered `IVehicleInputSource` providers (`TouchVehicleInput`, `KeyboardVehicleInput`) in `Update`, combines inputs, applies `VehicleInputResolver.ResolveConflicts` (default: `BrakePriority` when both pedals are pressed), and caches `CurrentInput` for `VehicleController.FixedUpdate`.
- **UI EventSystem Auto-Binding:** `InputSystemUIAutoBinder` runs via `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`, `AfterSceneLoad`, and `SceneManager.sceneLoaded` to guarantee every `InputSystemUIInputModule` has valid enabled default UI actions (safe with Domain Reload disabled).
- **Lifecycle Clearing:** Touch & keyboard state automatically clears on `PauseRun()`, `OnDisable()`, `OnApplicationFocus(false)`, `OnApplicationPause(true)`, `HandleCrashDetected()`, and scene transitions.

## 3. Script Responsibilities
- `Assets/_Game/Scripts/Input/VehicleInputRouter.cs` — Central router combining touch + keyboard sources, resolving simultaneous pedal conflicts, syncing visual pedal press states, and clearing input on disable/focus loss/pause.
- `Assets/_Game/Scripts/Input/TouchVehicleInput.cs` — Reads multi-touch hold state from the left `Brake` and right `Gas` `PedalButton` controls and mirrors live keyboard/touch visual state back to the pedals.
- `Assets/_Game/Scripts/Input/KeyboardVehicleInput.cs` — Reads New Input System `Keyboard.current` (`D`/`RightArrow` = Gas, `A`/`LeftArrow` = Brake/Reverse, `R` = optional dev reset). `Escape` pause toggle is handled in `GameplayController`.
- `Assets/_Game/Scripts/Input/VehicleInputResolver.cs` & `VehicleInputState.cs` — Immutable input snapshot and pure conflict resolution (`BrakePriority`, `GasPriority`, `CancelBoth`).
- `Assets/_Game/Scripts/Input/InputSystemUIAutoBinder.cs` — Ensures `InputSystemUIInputModule` pointer/touch actions remain bound across all scenes.
- `Assets/_Game/Scripts/UI/Controls/PedalButton.cs` — Touch-friendly mechanical pedal control with multi-touch `IPointerDownHandler`/`IPointerUpHandler`, `releaseOnPointerExit = false` (prevents finger drift from dropping throttle on mobile), `-18 px` downward push, `0.78` hinge squash, and lit depressed sprite swap.

## 4. Dependencies
- `com.unity.inputsystem` `1.20.1` (`activeInputHandler: 1`), `UnityEngine.EventSystems`, `UnityEngine.UI`. Legacy `UnityEngine.Input` is NOT used.

## 5. Scene Setup & Inspector Configuration
- `Gameplay.unity`: `VehicleInputRouter` sits on the input controller object referencing `KeyboardVehicleInput` and `TouchVehicleInput`; `TouchVehicleInput` references the left `BrakePedal` and right `GasPedal` (`PedalButton`) inside `GameplayCanvas/SafeArea`.
- Conflict priority is driven by `VehicleConfig.SimultaneousInputPriority` (default: `BrakePriority`).

## 6. Integration Instructions
- Additional input providers (e.g., gamepad or automated test driver) simply implement `IVehicleInputSource` and call `VehicleInputRouter.RegisterSource(source)`.
- Automated tests can also inject deterministic inputs via `VehicleController.SetOverrideInput(...)`.

## 7. Testing Instructions
- EditMode: `VehicleInputResolverTests` (verifies `BrakePriority`, `GasPriority`, `CancelBoth`, and input combination).
- Manual Mobile & Desktop: Hold Gas (`D`/`Right` or Right Pedal), Brake/Reverse (`A`/`Left` or Left Pedal), press both simultaneously (verifies brake priority), drag thumb slightly while holding Gas, press `Escape` or background app (verifies instant input release & auto-pause).

## 8. Known Limitations
- Gamepad stick/trigger input source is not bundled by default (extensible via `IVehicleInputSource`).
