namespace VR.MassPackagePurger.Models.Apps
{
    /// <summary>
    /// One rectangle of a treemap: <see cref="Index"/> is the position of its value in the input.
    /// </summary>
    public readonly record struct TreemapTile(int Index, double X, double Y, double Width, double Height);
}