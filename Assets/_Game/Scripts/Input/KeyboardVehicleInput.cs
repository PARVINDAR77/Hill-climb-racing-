using UnityEngine;
using UnityEngine.InputSystem;

namespace HillRacing.Input
{
    public sealed class KeyboardVehicleInput : MonoBehaviour, IVehicleInputSource
    {
        private InputAction gasAction;
        private InputAction brakeAction;
        private InputAction resetAction;

        private bool resetPending;
        private bool isBlocked;

        private void Awake()
        {
            gasAction = new InputAction("Gas", InputActionType.Button);
            gasAction.AddBinding("<Keyboard>/d");
            gasAction.AddBinding("<Keyboard>/rightArrow");

            brakeAction = new InputAction("Brake", InputActionType.Button);
            brakeAction.AddBinding("<Keyboard>/a");
            brakeAction.AddBinding("<Keyboard>/leftArrow");

            resetAction = new InputAction("ResetVehicle", InputActionType.Button);
            resetAction.AddBinding("<Keyboard>/r");
            resetAction.performed += HandleResetPerformed;
        }

        private void OnEnable()
        {
            isBlocked = false;
            gasAction?.Enable();
            brakeAction?.Enable();
            resetAction?.Enable();
        }

        private void OnDisable()
        {
            ClearInput();
            gasAction?.Disable();
            brakeAction?.Disable();
            resetAction?.Disable();
        }

        private void OnDestroy()
        {
            if (resetAction != null)
            {
                resetAction.performed -= HandleResetPerformed;
            }

            gasAction?.Dispose();
            brakeAction?.Dispose();
            resetAction?.Dispose();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                ClearInput();
                isBlocked = true;
            }
            else
            {
                isBlocked = false;
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                ClearInput();
                isBlocked = true;
            }
            else
            {
                isBlocked = false;
            }
        }

        public VehicleInputState ReadInput()
        {
            if (isBlocked || !isActiveAndEnabled)
            {
                return VehicleInputState.Empty;
            }

            float throttle = gasAction != null && gasAction.IsPressed() ? 1f : 0f;
            float brake = brakeAction != null && brakeAction.IsPressed() ? 1f : 0f;
            bool reset = resetPending;
            resetPending = false;

            return new VehicleInputState(throttle, brake, reset);
        }

        public void ClearInput()
        {
            resetPending = false;
        }

        private void HandleResetPerformed(InputAction.CallbackContext context)
        {
            if (!isBlocked && isActiveAndEnabled)
            {
                resetPending = true;
            }
        }
    }
}
