using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Models;
using VR.MassPackagePurger.Models.Enums;

namespace VR.MassPackagePurger.ViewModels.Interfaces
{
    public interface IUninstallDialogService
    {
        /// <summary>
        /// Runs the uninstall wizard (confirm → uninstall → leftovers) modally.
        /// </summary>
        /// <returns>True when something was removed, so the app list should be reloaded.</returns>
        bool Run(IReadOnlyList<InstalledApp> targets, IReadOnlyList<InstalledApp> allApps, bool preferQuiet);

        /// <summary>
        /// Manual uninstall: only the leftover search and removal, no uninstaller is run.
        /// </summary>
        bool RunManual(IReadOnlyList<InstalledApp> targets, IReadOnlyList<InstalledApp> allApps);

        /// <summary>
        /// Orphaned folders (Program Files, data folders, saves, Steam libraries) that belong to no installed app.
        /// </summary>
        bool RunOrphanCleanup(IReadOnlyList<InstalledApp> allApps, OrphanLocations locations);
    }
}