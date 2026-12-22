using VR.MassPackagePurger.Startup;

namespace VR.MassPackagePurger.Models.Apps
{
    /// <summary>
    /// One autostart entry of an app (Run key, startup folder, task, service...), as found by the scan.
    /// </summary>
    public record AutostartInfo(string Name, StartupKind Kind, string Location, string Command, bool IsEnabled);
}