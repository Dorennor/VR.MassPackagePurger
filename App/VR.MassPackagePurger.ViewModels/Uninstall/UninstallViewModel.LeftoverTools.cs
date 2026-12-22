using System.Collections;
using System.IO;

using CommunityToolkit.Mvvm.Input;

using VR.MassPackagePurger.ViewModels.Leftovers;

namespace VR.MassPackagePurger.ViewModels.Uninstall
{
    /// <summary>
    /// BCU junk window tools: right-click Open / Copy, and Export of the shown list to a text file.
    /// </summary>
    public partial class UninstallViewModel
    {
        /// <summary>
        /// Copies the selected rows (the list's SelectedItems) one line each.
        /// </summary>
        [RelayCommand]
        private void CopyLeftovers(IList? selected)
        {
            var rows = selected?.OfType<LeftoverRowViewModel>().ToList() ?? [];

            if (rows.Count == 0)
                return;

            this.shellService.CopyText(string.Join(Environment.NewLine, rows.Select(row => row.Describe())));
        }

        [RelayCommand]
        private void ExportLeftovers()
        {
            var rows = this.LeftoversView.Cast<LeftoverRowViewModel>().ToList();

            if (rows.Count == 0)
                return;

            var path = this.dialogService.PickSaveFile(Loc.Get("Leftovers_Export"), "Leftovers.txt", Loc.Get("Leftovers_ExportFilter"));

            if (path is null)
                return;

            try
            {
                File.WriteAllLines(path, rows.Select(row => row.Describe()));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                this.dialogService.ShowError(Loc.Get("Leftovers_Export"), Loc.Format("Leftovers_ExportFailed", ex.Message));
            }
        }
    }
}