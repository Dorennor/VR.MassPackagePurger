using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Leftovers;
using VR.MassPackagePurger.Models.Settings;

namespace VR.MassPackagePurger.Cli
{
    public sealed partial class CliApp
    {
        /// <summary>
        /// BCU /J: leftovers of at least the given confidence, removed after one more confirmation. Protected folders are
        /// never part of the results; files go to the Recycle Bin and registry entries are backed up as in the GUI.
        /// </summary>
        private async Task<int> CleanUpAsync(IReadOnlyList<InstalledApp> targets, IReadOnlyList<InstalledApp> allApps, LeftoverConfidence level,
            CliOptions options, CliOutput output)
        {
            if (targets.Count == 0)
            {
                output.Line("No applications to look for leftovers of.");

                return CliExitCodes.Success;
            }

            output.Line($"Starting junk cleanup with a minimum confidence level of {level}");

            if (options.DryRun)
                output.Line("Note: The applications are still installed, so results may differ from the actual cleanup performed after they are uninstalled.");

            var progress = new SyncProgress<CatalogProgress>(step => output.Detail(step.Message + " " + step.Detail));
            var found = await this.leftovers.FindAsync(targets, allApps, progress, CancellationToken.None);
            var items = found.Items.Where(item => item.Confidence >= level && !item.IsGameSave).ToList();

            foreach (var save in found.Items.Where(item => item.IsGameSave))
                output.Line($"Game saves, kept: {save.Location}");

            foreach (var path in found.ProtectedSkipped)
                output.Detail("Protected, skipped: " + path);

            if (items.Count == 0)
            {
                output.Line("No remaining junk found for any target applications.");

                return CliExitCodes.Success;
            }

            if (options.DryRun)
                output.Line("The following junk items would be deleted:");
            else
                output.Line("The following junk items will be deleted:");

            foreach (var item in items)
                output.Line($"[{item.Confidence}] {item.AppName}: {item.Location}");

            if (options.DryRun)
                return CliExitCodes.Success;

            if (!options.Unattended && !output.Confirm("Do you want to continue?"))
                return Cancelled(output);

            var backup = this.ShouldBackUpRegistry(items, options, output);
            var result = await this.leftovers.RemoveAsync(items, backup, false, progress, CancellationToken.None);
            output.Line($"Removed {result.Removed} of {items.Count} junk items.");

            foreach (var failure in result.Failed)
                output.Line("Failed: " + failure);

            if (backup && result.BackupDirectory.Length > 0)
                output.Line("Registry backup: " + result.BackupDirectory);

            return CliExitCodes.Success;
        }

        /// <summary>
        /// The GUI's setting; "Ask" asks here too, and unattended runs keep the backup.
        /// </summary>
        private bool ShouldBackUpRegistry(IReadOnlyList<LeftoverItem> items, CliOptions options, CliOutput output)
        {
            if (!items.Any(item => item.Kind is LeftoverKind.RegistryKey or LeftoverKind.RegistryValue))
                return false;

            if (this.settings.Leftovers.RegistryBackup == AskMode.Always)
                return true;

            if (this.settings.Leftovers.RegistryBackup == AskMode.Never)
                return false;

            if (options.Unattended)
                return true;

            return output.Confirm("Back up the registry entries before deleting them?");
        }
    }
}