namespace VR.MassPackagePurger.Apps
{
    /// <summary>
    /// Step <paramref name="Current"/> of <paramref name="Total"/> and what it is busy with.
    /// </summary>
    public sealed record AppScanProgress(string Step, string? Detail, int Current, int Total);
}
