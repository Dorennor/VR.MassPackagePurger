using CommunityToolkit.Mvvm.Input;

namespace VR.MassPackagePurger.ViewModels.Uninstall
{
    /// <summary>
    /// BCU progress window tools, per row (right-click menu of the uninstall list): skip, terminate, run again,
    /// uninstall manually, open the install folder, properties.
    /// </summary>
    public partial class UninstallViewModel
    {
        [RelayCommand]
        private void SkipRow(UninstallRowViewModel? row)
        {
            if (row?.Item is { } item && this.session is { } current)
                current.Skip(item);
        }

        [RelayCommand]
        private void TerminateRow(UninstallRowViewModel? row)
        {
            if (row?.Item is not { } item || this.session is not { } current)
                return;

            if (this.dialogService.Confirm(Loc.Get("Wizard_TerminateTitle"), Loc.Format("Wizard_TerminateText", row.App.Name), Loc.Get("Wizard_Terminate")))
                current.Terminate(item);
        }

        /// <summary>
        /// BCU "Run uninstaller": queue a waiting, failed or skipped one again, with its own window.
        /// </summary>
        [RelayCommand]
        private void RunRowAgain(UninstallRowViewModel? row)
        {
            if (row?.Item is { } item && this.session is { } current)
                current.RunAgain(item);
        }

        /// <summary>
        /// BCU "Uninstall manually" from the progress window: the app is held back, its leftovers are searched and removed
        /// in a second wizard; when something was removed it counts as done, else it waits for its turn again.
        /// </summary>
        [RelayCommand]
        private void UninstallRowManually(UninstallRowViewModel? row)
        {
            if (row?.Item is not { } item || this.session is not { } current || row.IsRunning)
                return;

            current.BeginManual(item);
            var removed = this.uninstallDialogService.RunManual([row.App], this.allApps);
            current.EndManual(item, removed);
        }

        [RelayCommand]
        private void OpenRowFolder(UninstallRowViewModel? row)
        {
            if (row is { HasInstallFolder: true })
                this.shellService.OpenFolder(row.App.InstallLocation);
        }

        [RelayCommand]
        private void ShowRowProperties(UninstallRowViewModel? row)
        {
            if (row is not null)
                this.propertiesDialogService.Show([row.Display]);
        }
    }
}