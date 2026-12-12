namespace HillRacing.Gameplay
{
    public enum GameplayRunState
    {
        Initializing = 0,
        Ready = 1,
        Playing = 2,
        Paused = 3,
        Crashing = 4,
        GameOver = 5,
        Restarting = 6,
        Loading = 7,
        OutOfFuel = 8,
        Results = 9
    }

    public enum CrashReason
    {
        None = 0,
        DriverHeadImpact = 1,
        Overturned = 2,
        OutOfFuel = 3,
        OutOfBounds = 4,
        VehicleImpact = 5
    }
}
