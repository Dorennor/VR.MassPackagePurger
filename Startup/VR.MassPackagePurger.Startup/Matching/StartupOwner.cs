namespace VR.MassPackagePurger.Startup.Matching
{
    /// <summary>
    /// What is known about an app that may own autostart entries. A location that isn't the app's own folder
    /// (such as Program Files itself) must be null.
    /// </summary>
    public record StartupOwner(string? Name, string? InstallLocation, string? UninstallerLocation);
}
