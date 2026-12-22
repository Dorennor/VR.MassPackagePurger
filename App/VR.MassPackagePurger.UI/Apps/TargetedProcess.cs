namespace VR.MassPackagePurger.UI.Apps
{
    /// <param name="Name">Process name, shown while dragging.</param>
    /// <param name="Path">Its executable.</param>
    public sealed record TargetedProcess(string Name, string Path);
}