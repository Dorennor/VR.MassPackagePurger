namespace VR.MassPackagePurger.Models.Apps
{
    /// <summary>
    /// App list loading progress. <see cref="Total"/> is 0 while the amount of work is unknown.
    /// </summary>
    public record CatalogProgress(string Message, string? Detail, int Current, int Total);
}