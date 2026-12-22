namespace VR.MassPackagePurger.Models.Apps
{
    /// <summary>
    /// Apps found for picked folders: registered apps installed there, or entries created from the folder itself.
    /// </summary>
    /// <param name="Apps">What can be uninstalled.</param>
    /// <param name="EmptyFolders">Folders where nothing was found.</param>
    public sealed record FolderAppsResult(IReadOnlyList<InstalledApp> Apps, IReadOnlyList<string> EmptyFolders);
}