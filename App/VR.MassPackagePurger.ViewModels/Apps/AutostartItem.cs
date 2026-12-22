namespace VR.MassPackagePurger.ViewModels.Apps
{
    /// <summary>
    /// An autostart entry as the details pane and Properties window show it.
    /// </summary>
    public record AutostartItem(string Name, string Location, string Command, bool IsEnabled, string StateText);
}