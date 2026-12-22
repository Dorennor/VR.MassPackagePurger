using CommunityToolkit.Mvvm.Input;

using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Models;
using VR.MassPackagePurger.Services.Helpers;
using VR.MassPackagePurger.ViewModels.Helpers;

namespace VR.MassPackagePurger.ViewModels
{
    /// <summary>
    /// BCU tools that start from something other than the list: a window, file or folder, Program Files, manual uninstall.
    /// </summary>
    public partial class MainViewModel
    {
        private IReadOnlyList<InstalledApp> AllApps => [.. this.Apps.Select(app => app.App)];

        /// <summary>
        /// BCU "Uninstall by window, shortcut or file": the apps in the picked program's folder go to the uninstall wizard.
        /// </summary>
        [RelayCommand]
        private async Task UninstallByTargetAsync()
        {
            var paths = this.targetDialogService.PickTargets();

            if (paths.Count == 0)
                return;

            var folders = TargetFolders.Resolve(paths);

            if (folders.Count == 0)
            {
                this.dialogService.ShowInfo(Loc.Get("Target_Title"), Loc.Get("Target_NoFolder"), string.Join(Environment.NewLine, paths));

                return;
            }

            if (await this.FindAppsInFoldersAsync(folders) is not { } apps)
                return;

            await this.RunUninstallAndReloadAsync(apps, true);
        }

        /// <summary>
        /// BCU "Uninstall from directory": apps with an uninstaller go through the wizard, the rest are removed manually.
        /// </summary>
        [RelayCommand]
        private async Task UninstallFromDirectoryAsync()
        {
            if (this.dialogService.PickFolder(Loc.Get("FromDir_Pick")) is not { } folder)
                return;

            if (await this.FindAppsInFoldersAsync([folder]) is not { } apps)
                return;

            var withUninstaller = apps.Where(app => app.HasRealUninstaller).ToList();
            var manual = apps.Where(app => !app.HasRealUninstaller).ToList();
            var all = this.AllApps;
            var changed = false;

            if (withUninstaller.Count > 0)
                changed = this.uninstallDialogService.Run(withUninstaller, all, this.PreferQuietUninstall);

            if (manual.Count > 0)
                changed |= this.uninstallDialogService.RunManual(manual, all);

            if (changed)
                await this.ReloadAsync();
        }

        /// <summary>
        /// BCU "Clean up Program Files", extended: the user picks the locations (remembered), then reviews what was found.
        /// </summary>
        [RelayCommand]
        private async Task FindOrphanedFoldersAsync()
        {
            if (this.orphanScopeDialogService.Pick(this.Settings.Leftovers.OrphanLocations) is not { } locations)
                return;

            this.Settings.Leftovers.OrphanLocations = locations;
            this.settingsStore.Save(this.Settings);

            if (this.uninstallDialogService.RunOrphanCleanup(this.AllApps, locations))
                await this.ReloadAsync();
        }

        /// <summary>
        /// BCU "Uninstall manually" (Ctrl+Shift+Del): leftovers only, for apps whose uninstaller is broken or missing.
        /// </summary>
        [RelayCommand]
        private async Task UninstallManuallyAsync()
        {
            var targets = this.GetTargets();

            if (targets.Count == 0)
                return;

            if (this.uninstallDialogService.RunManual([.. targets.Select(app => app.App)], this.AllApps))
                await this.ReloadAsync();
        }

        private async Task RunUninstallAndReloadAsync(IReadOnlyList<InstalledApp> apps, bool quiet)
        {
            if (this.uninstallDialogService.Run(apps, this.AllApps, quiet))
                await this.ReloadAsync();
        }

        /// <summary>
        /// Looks for apps in the folders with the busy overlay up; null (after telling the user) when nothing was found.
        /// </summary>
        private async Task<IReadOnlyList<InstalledApp>?> FindAppsInFoldersAsync(IReadOnlyList<string> folders)
        {
            if (this.IsLoading)
                return null;

            FolderAppsResult result;
            this.IsLoading = true;
            this.IsProgressIndeterminate = true;
            this.ProgressText = Loc.Get("FromDir_Searching");
            this.ProgressDetail = string.Join(Environment.NewLine, folders);

            try
            {
                result = await this.appCatalog.FindInFoldersAsync(this.AllApps, folders);
            }
            finally
            {
                this.IsLoading = false;
            }

            if (result.Apps.Count == 0)
            {
                this.dialogService.ShowInfo(Loc.Get("FromDir_NothingTitle"), Loc.Get("FromDir_Nothing"), string.Join(Environment.NewLine, folders));

                return null;
            }

            if (result.EmptyFolders.Count > 0)
                this.dialogService.ShowInfo(Loc.Get("FromDir_NothingTitle"), Loc.Get("FromDir_SomeNothing"), string.Join(Environment.NewLine, result.EmptyFolders));

            return result.Apps;
        }
    }
}