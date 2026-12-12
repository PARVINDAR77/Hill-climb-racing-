using System;
using HillRacing.Configuration;

namespace HillRacing.Input
{
    public static class VehicleInputResolver
    {
        public static VehicleInputState Combine(VehicleInputState first, VehicleInputState second)
        {
            float throttle = Math.Max(first.Throttle, second.Throttle);
            float brake = Math.Max(first.Brake, second.Brake);
            bool reset = first.ResetRequested || second.ResetRequested;
            return new VehicleInputState(throttle, brake, reset);
        }

        public static VehicleInputState ResolveConflicts(
            VehicleInputState rawInput,
            SimultaneousInputPriority priority)
        {
            if (!rawInput.HasBothPedals)
            {
                return rawInput;
            }

            switch (priority)
            {
                case SimultaneousInputPriority.BrakePriority:
                    return new VehicleInputState(0f, rawInput.Brake, rawInput.ResetRequested);

                case SimultaneousInputPriority.GasPriority:
                    return new VehicleInputState(rawInput.Throttle, 0f, rawInput.ResetRequested);

                case SimultaneousInputPriority.CancelBoth:
                default:
                    return new VehicleInputState(0f, 0f, rawInput.ResetRequested);
            }
        }
    }
}
