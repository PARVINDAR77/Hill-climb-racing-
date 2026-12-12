# Vehicle Controls & Input Architecture — Hill Climb Race

**Phase:** Phase 3 — Vehicle Physics, Suspension, Driving Controls & Playable Prototype  
**Input Backend:** New Unity Input System (`com.unity.inputsystem` `1.20.1`, `activeInputHandler: 1`)  
**Status:** Implemented (Roslyn compile & static integrity verified; Editor & Android device testing pending)

---

## 1. Input Abstraction Layer (`HillRacing.Input`)

Vehicle physics scripts never read keyboard keys, mouse buttons, or UI widgets directly. All input flows through a unified, testable pipeline:

```text
KeyboardVehicleInput (Unity.InputSystem) ──┐
                                           ├──► VehicleInputRouter ──► VehicleInputResolver ──► VehicleController
TouchVehicleInput (PedalButton UI)       ──┘       (Combine Max)         (ResolveConflicts)      (FixedUpdate)
```

| Script | Responsibility |
|---|---|
| `VehicleInputState` | Immutable value struct storing `Throttle` `[0..1]`, `Brake` `[0..1]`, and `ResetRequested`, with `NaN` protection and deadzone clamping (`0.01`). |
| `IVehicleInputSource` | Interface exposing `VehicleInputState ReadInput()` and `void ClearInput()`. Enables future gamepad or AI/replay sources without touching vehicle physics. |
| `VehicleInputResolver` | Pure static helper providing `Combine(first, second)` (max pedal value + logical OR reset) and `ResolveConflicts(raw, priority)`. |
| `KeyboardVehicleInput` | New Input System `InputAction` bindings for Windows/Editor testing. |
| `TouchVehicleInput` | Reads `PedalButton.Value` from on-screen Gas/Brake touch pedals and Reset button clicks. |
| `VehicleInputRouter` | Scene coordinator that polls registered sources each `Update()`, resolves conflicts according to `VehicleConfig.SimultaneousInputPriority`, latches reset requests, and clears all inputs on disable/focus-loss/pause. |

---

## 2. Control Mappings

### 2.1 Keyboard Controls (Windows / Unity Editor)

Implemented strictly via `UnityEngine.InputSystem.InputAction` (`KeyboardVehicleInput.cs`; zero legacy `UnityEngine.Input` calls):

| Action | Bindings | Ground Behavior | Airborne Behavior |
|---|---|---|---|
| **Gas** | `D` or `Right Arrow` | Progressive forward wheel motor torque | Rotates vehicle nose upward (`+Z` CCW) |
| **Brake / Reverse** | `A` or `Left Arrow` | Progressive braking while moving forward; transitions to reverse below `0.45 u/s` | Rotates vehicle nose downward (`-Z` CW) |
| **Reset Vehicle** | `R` | Cleanly resets/respawns vehicle at spawn point with zero velocity and cleared inputs | Same |

### 2.2 Mobile Touch Controls (`VehicleControls.prefab`)

Asset path: `Assets/_Game/Prefabs/UI/VehicleControls.prefab`.

- **Canvas Setup:** Screen Space Overlay, `CanvasScaler` Scale With Screen Size (`1920 × 1080`, `Match = 0.5`), `GraphicRaycaster`, wrapped inside `SafeAreaController` so pedals never collide with notched displays, rounded corners, or Android navigation gestures.
- **Brake Pedal (Bottom-Left):** `320 × 260` px touch target anchored bottom-left inside safe area; original sprites `SPR_UI_Pedal_Brake_Normal.png` / `SPR_UI_Pedal_Brake_Pressed.png`.
- **Gas Pedal (Bottom-Right):** `320 × 260` px touch target anchored bottom-right inside safe area; original sprites `SPR_UI_Pedal_Gas_Normal.png` / `SPR_UI_Pedal_Gas_Pressed.png`.
- **Reset Button (Top-Right):** `116 × 116` px button (`SPR_UI_Button_Reset.png`) triggering `TouchVehicleInput` reset latch.
- **Dev Telemetry Panel (Top-Left):** Optional `VehicleDebugOverlay` displaying live physics speed, angles, wheel spin, motor commands, ground contact state, and suspension displacement (throttled to `0.1s` refresh with a preallocated `StringBuilder` for minimal GC impact).

---

## 3. Multi-Touch & Input Cancellation Safety (`PedalButton.cs`)

`PedalButton` implements `IPointerDownHandler`, `IPointerUpHandler`, `IPointerExitHandler`, and `ICancelHandler`:

- **Pointer ID Isolation:** Each pedal latches `activePointerId` on `OnPointerDown`. A second finger pressing the opposite pedal or another UI button cannot steal or clear the first pedal's pointer ID, supporting full two-thumb multitouch.
- **Visual Press Feedback:** Swaps to the pressed sprite and applies subtle scale feedback (`0.94×`) on press, reverting immediately on release.
- **Zero Stuck Inputs:** `ForceRelease()` runs automatically on `OnPointerUp`, `OnPointerExit` (when finger slides off the pedal), `OnCancel`, `OnDisable`, `OnApplicationFocus(false)`, and `OnApplicationPause(true)`. Both `KeyboardVehicleInput` and `VehicleInputRouter` also clear all latched state on focus loss and application pause.

---

## 4. Simultaneous Input Conflict Resolution

Configured via `VehicleConfig.SimultaneousInputPriority` (applied to `VehicleInputRouter` during `VehicleController.Initialize`):

| Mode | Behavior When Both Gas & Brake Are Held | Default? |
|---|---|---|
| `BrakePriority` | Suppresses Throttle to `0`, passes Brake through cleanly | **Default** (safe, predictable stop/pitch-down) |
| `GasPriority` | Suppresses Brake to `0`, passes Throttle through | Optional per vehicle |
| `CancelBoth` | Sets both Throttle and Brake to `0` (natural coast) | Optional per vehicle |

Reset requests are always preserved regardless of conflict resolution mode.
