using System.IO;

using CommunityToolkit.Mvvm.Input;

namespace VR.MassPackagePurger.ViewModels.Main
{
    /// <summary>
    /// File menu exports of the target apps (checked, else selected), as in BCU.
    /// </summary>
    public partial class MainViewModel
    {
        [RelayCommand]
        private void ExportData()
        {
            var apps = this.GetTargets().Select(app => app.App).ToList();

            if (apps.Count == 0)
                return;

            var path = this.dialogService.PickSaveFile(Loc.Get("Export_DataTitle"), "Apps", Loc.Get("Export_DataFilter"));

            if (path is not null)
                this.WriteExport(path, () => this.appExporter.ExportData(apps, path));
        }

        [RelayCommand]
        private void ExportBatchScript()
        {
            var apps = this.GetTargets().Select(app => app.App).ToList();

            if (apps.Count == 0)
                return;

            var path = this.dialogService.PickSaveFile(Loc.Get("Export_BatchTitle"), "Uninstall", Loc.Get("Export_BatchFilter"));

            if (path is not null)
                this.WriteExport(path, () => File.WriteAllLines(path, this.appExporter.CreateBatchScript(apps)));
        }

        [RelayCommand]
        private void ExportStoreScript()
        {
            var apps = this.GetTargets().Select(app => app.App).ToList();
            var lines = this.appExporter.CreateStoreRemoveScript(apps);

            if (lines.Count == 0)
                return;

            var path = this.dialogService.PickSaveFile(Loc.Get("Export_StoreTitle"), "Remove Store apps", Loc.Get("Export_StoreFilter"));

            if (path is not null)
                this.WriteExport(path, () => File.WriteAllLines(path, lines));
        }

        private void WriteExport(string path, Action write)
        {
            try
            {
                write();
                this.shellService.SelectInExplorer(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
            {
                this.dialogService.ShowError(Loc.Get("Export_Error"), ex.Message);
            }
        }
    }
}