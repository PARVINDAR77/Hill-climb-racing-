namespace HillRacing.Core
{
    public enum MenuScreenTab
    {
        Home = 0,
        Vehicles = 1,
        Stages = 2,
        Garage = 3,
        Settings = 4
    }

    /// <summary>
    /// Transient cross-scene session routing state (never persisted to disk).
    /// Allows Game Over -> Garage deep-linking without static singletons leaking across Play Mode runs.
    /// </summary>
    public sealed class AppSessionState
    {
        public MenuScreenTab RequestedMenuTab { get; set; } = MenuScreenTab.Home;

        public MenuScreenTab ConsumeRequestedMenuTab()
        {
            MenuScreenTab tab = RequestedMenuTab;
            RequestedMenuTab = MenuScreenTab.Home;
            return tab;
        }
    }
}
