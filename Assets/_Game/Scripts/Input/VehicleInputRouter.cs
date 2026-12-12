using System;
using System.Collections.Generic;
using HillRacing.Configuration;
using UnityEngine;

namespace HillRacing.Input
{
    public sealed class VehicleInputRouter : MonoBehaviour
    {
        [Header("Configured Input Sources")]
        [SerializeField] private KeyboardVehicleInput keyboardInput;
        [SerializeField] private TouchVehicleInput touchInput;
        [SerializeField] private SimultaneousInputPriority conflictPriority = SimultaneousInputPriority.BrakePriority;

        private readonly List<IVehicleInputSource> registeredSources = new List<IVehicleInputSource>(4);
        private VehicleInputState rawCombinedInput;
        private VehicleInputState currentResolvedInput;
        private bool latchedResetRequested;

        public VehicleInputState RawInput => rawCombinedInput;
        public VehicleInputState CurrentInput => currentResolvedInput;
        public SimultaneousInputPriority ConflictPriority => conflictPriority;

        public event Action ResetRequested;

        public void SetConflictPriority(SimultaneousInputPriority priority)
        {
            conflictPriority = priority;
        }

        public void RegisterSource(IVehicleInputSource source)
        {
            if (source != null && !registeredSources.Contains(source))
            {
                registeredSources.Add(source);
            }
        }

        public void UnregisterSource(IVehicleInputSource source)
        {
            if (source != null)
            {
                registeredSources.Remove(source);
            }
        }

        public void ConfigureSources(KeyboardVehicleInput keyboard, TouchVehicleInput touch)
        {
            registeredSources.Clear();
            keyboardInput = keyboard;
            touchInput = touch;
            RegisterSerializedSources();
        }

        private void Awake()
        {
            RegisterSerializedSources();
        }

        private void OnDisable()
        {
            ClearAllInputs();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                ClearAllInputs();
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                ClearAllInputs();
            }
        }

        private void Update()
        {
            PollInputSources();
        }

        public void PollInputSources()
        {
            VehicleInputState combined = VehicleInputState.Empty;

            for (int i = 0; i < registeredSources.Count; i++)
            {
                IVehicleInputSource source = registeredSources[i];
                if (source == null)
                {
                    continue;
                }

                combined = VehicleInputResolver.Combine(combined, source.ReadInput());
            }

            rawCombinedInput = combined;
            currentResolvedInput = VehicleInputResolver.ResolveConflicts(combined, conflictPriority);
            touchInput?.SyncVisualFeedback(rawCombinedInput.HasThrottle, rawCombinedInput.HasBrake);

            if (combined.ResetRequested)
            {
                latchedResetRequested = true;
                ResetRequested?.Invoke();
            }
        }

        public bool ConsumeResetRequest()
        {
            if (!latchedResetRequested)
            {
                return false;
            }

            latchedResetRequested = false;
            return true;
        }

        public void ClearAllInputs()
        {
            for (int i = 0; i < registeredSources.Count; i++)
            {
                registeredSources[i]?.ClearInput();
            }

            rawCombinedInput = VehicleInputState.Empty;
            currentResolvedInput = VehicleInputState.Empty;
            latchedResetRequested = false;
            touchInput?.SyncVisualFeedback(false, false);
        }

        public void SetTouchPedalsVisible(bool visible)
        {
            touchInput?.SetPedalsVisible(visible);
        }

        private void RegisterSerializedSources()
        {
            if (keyboardInput != null)
            {
                RegisterSource(keyboardInput);
            }

            if (touchInput != null)
            {
                RegisterSource(touchInput);
            }
        }
    }
}
