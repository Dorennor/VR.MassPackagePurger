using VR.MassPackagePurger.Models.Apps;

namespace VR.MassPackagePurger.Interfaces.Apps
{
    /// <summary>
    /// Finds the installed apps (registry, Steam, Store, Chocolatey, Scoop, Windows features, orphaned folders...).
    /// </summary>
    public interface IAppCatalog
    {
        /// <summary>
        /// Everything except Windows updates (KB), which come from <see cref="LoadWindowsUpdatesAsync"/>.
        /// </summary>
        Task<IReadOnlyList<InstalledApp>> LoadAsync(IProgress<CatalogProgress>? progress, CancellationToken cancellationToken);

        /// <summary>
        /// Windows updates come from the Windows Update service, which sometimes needs half a minute; they are loaded on their
        /// own, so the app list does not wait for them.
        /// </summary>
        Task<IReadOnlyList<InstalledApp>> LoadWindowsUpdatesAsync(CancellationToken cancellationToken);

        /// <summary>
        /// BCU "uninstall by target / from directory": registered apps installed in the folders, else entries created from
        /// the folder contents (its executables and uninstallers).
        /// </summary>
        Task<FolderAppsResult> FindInFoldersAsync(IReadOnlyList<InstalledApp> allApps, IReadOnlyList<string> folders);
    }
}