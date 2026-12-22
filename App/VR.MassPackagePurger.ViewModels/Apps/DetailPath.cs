namespace VR.MassPackagePurger.ViewModels.Apps
{
    /// <summary>
    /// A location shown in the details pane; <see cref="IsRegistry"/> opens Regedit instead of Explorer.
    /// </summary>
    public record DetailPath(string Label, string Path, bool IsRegistry);
}