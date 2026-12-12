namespace HillRacing.Input
{
    public interface IVehicleInputSource
    {
        VehicleInputState ReadInput();
        void ClearInput();
    }
}
