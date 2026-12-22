using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Leftovers;

namespace VR.MassPackagePurger.Interfaces.Leftovers
{
    public interface ILeftoverService
    {
        /// <summary>
        /// Reads where the apps keep their data from their own files. Call it before the uninstall, while they are still there.
        /// </summary>
        Task RememberAsync(IReadOnlyList<InstalledApp> targets);

        /// <param name="targets">Apps that were removed.</param>
        /// <param name="allApps">The whole app list from before the uninstall; folders still used by other apps score lower.</param>
        Task<LeftoverSearchResult> FindAsync(IReadOnlyList<InstalledApp> targets, IReadOnlyList<InstalledApp> allApps,
            IProgress<CatalogProgress>? progress, CancellationToken cancellationToken);

        /// <summary>
        /// BCU "Clean up Program Files", extended: folders in the chosen locations that belong to no installed app.
        /// </summary>
        Task<LeftoverSearchResult> FindOrphansAsync(IReadOnlyList<InstalledApp> allApps, OrphanLocations locations, CancellationToken cancellationToken);

        /// <summary>
        /// Deletes the items, exporting registry items to .reg first when <paramref name="backupRegistry"/> is set. Protected paths are checked again right before each deletion.
        /// </summary>
        /// <param name="permanently">Also what can't go to the Recycle Bin; such items stay otherwise.</param>
        /// <exception cref="IOException">The backup folder can't be created: nothing was removed.</exception>
        Task<LeftoverRemovalResult> RemoveAsync(IReadOnlyList<LeftoverItem> items, bool backupRegistry, bool permanently, IProgress<CatalogProgress>? progress,
            CancellationToken cancellationToken);

        /// <summary>
        /// Shows the item in Explorer, Registry Editor or the Windows tool for it.
        /// </summary>
        /// <returns>False when it is already gone or can't be opened.</returns>
        bool TryOpen(LeftoverItem item);
    }
}