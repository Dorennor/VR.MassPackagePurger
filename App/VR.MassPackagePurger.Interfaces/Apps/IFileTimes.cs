namespace VR.MassPackagePurger.Interfaces.Apps
{
    /// <summary>
    /// File system time stamps; null when the path does not exist or can't be read.
    /// </summary>
    public interface IFileTimes
    {
        DateTime? GetFileCreationTime(string? path);

        DateTime? GetDirectoryCreationTime(string? path);

        DateTime? GetDirectoryLastWriteTime(string? path);
    }
}