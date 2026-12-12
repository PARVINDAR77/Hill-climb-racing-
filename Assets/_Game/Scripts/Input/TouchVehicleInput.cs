using HillRacing.UI.Controls;
using UnityEngine;
using UnityEngine.UI;

namespace HillRacing.Input
{
    public sealed class TouchVehicleInput : MonoBehaviour, IVehicleInputSource
    {
        [Header("Touch Controls")]
        [SerializeField] private PedalButton gasPedal;
        [SerializeField] private PedalButton brakePedal;
        [SerializeField] private Button resetButton;

        private bool resetPending;

        public void Configure(PedalButton gas, PedalButton brake, Button reset = null)
        {
            UnbindResetButton();
            gasPedal = gas;
            brakePedal = brake;
            resetButton = reset;
            BindResetButton();
        }

        private void OnEnable()
        {
            BindResetButton();
        }

        private void OnDisable()
        {
            UnbindResetButton();
            ClearInput();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                ClearInput();
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                ClearInput();
            }
        }

        public VehicleInputState ReadInput()
        {
            if (!isActiveAndEnabled)
            {
                return VehicleInputState.Empty;
            }

            float throttle = gasPedal != null ? gasPedal.Value : 0f;
            float brake = brakePedal != null ? brakePedal.Value : 0f;
            bool reset = resetPending;
            resetPending = false;

            return new VehicleInputState(throttle, brake, reset);
        }

        public void ClearInput()
        {
            resetPending = false;
            gasPedal?.SetExternalVisualPressed(false);
            brakePedal?.SetExternalVisualPressed(false);
            gasPedal?.ForceRelease();
            brakePedal?.ForceRelease();
        }

        public void SyncVisualFeedback(bool throttleActive, bool brakeActive)
        {
            gasPedal?.SetExternalVisualPressed(throttleActive);
            brakePedal?.SetExternalVisualPressed(brakeActive);
        }

        public void SetPedalsVisible(bool visible)
        {
            if (!visible)
            {
                ClearInput();
            }

            if (gasPedal != null)
            {
                gasPedal.gameObject.SetActive(visible);
            }

            if (brakePedal != null)
            {
                brakePedal.gameObject.SetActive(visible);
            }
        }

        private void BindResetButton()
        {
            if (resetButton != null)
            {
                resetButton.onClick.RemoveListener(HandleResetButtonClicked);
                resetButton.onClick.AddListener(HandleResetButtonClicked);
            }
        }

        private void UnbindResetButton()
        {
            if (resetButton != null)
            {
                resetButton.onClick.RemoveListener(HandleResetButtonClicked);
            }
        }

        private void HandleResetButtonClicked()
        {
            resetPending = true;
        }
    }
}
