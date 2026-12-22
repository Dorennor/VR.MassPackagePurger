using System.Diagnostics;
using System.IO;
using System.Reflection;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using VR.MassPackagePurger.Models.Settings;

namespace VR.MassPackagePurger.ViewModels.Main
{
    /// <summary>
    /// Tools and Help menus (BCU): Windows tools, restore point, about, logs, reset settings, uninstall this app.
    /// </summary>
    public partial class MainViewModel
    {
        private bool resetSettingsOnClose;

        [ObservableProperty]
        private bool isCreatingRestorePoint;

        public bool CanCreateRestorePoint => this.systemTools.IsRestoreAvailable;

        /// <summary>
        /// The Inno Setup uninstaller next to the exe; missing in a portable copy.
        /// </summary>
        public bool CanUninstallThisApp => File.Exists(this.appPaths.SelfUninstallerPath);

        public static string AppVersion =>
            Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "?";

        /// <summary>
        /// After a change the list is scanned again, so the Startup column never shows the old state.
        /// </summary>
        [RelayCommand]
        private async Task OpenStartupManagerAsync()
        {
            if (this.startupManagerDialogService.Show())
                await this.ReloadAsync();
        }

        [RelayCommand]
        private void OpenHistory()
        {
            this.historyDialogService.Show();
        }

        [RelayCommand]
        private async Task CreateRestorePointAsync()
        {
            this.IsCreatingRestorePoint = true;

            try
            {
                var error = await this.systemTools.CreateRestorePointAsync(Loc.Get("Tools_RestorePointName"));

                if (error is null)
                    this.dialogService.ShowInfo(Loc.Get("Tools_RestorePoint"), Loc.Get("Tools_RestorePointDone"));
                else
                    this.dialogService.ShowError(Loc.Get("Tools_RestorePoint"), error);
            }
            finally
            {
                this.IsCreatingRestorePoint = false;
            }
        }

        [RelayCommand]
        private void StartDiskCleanup()
        {
            this.RunTool(this.systemTools.StartDiskCleanup);
        }

        [RelayCommand]
        private void StartUninstallTroubleshooter()
        {
            this.RunTool(this.systemTools.StartUninstallTroubleshooter);
        }

        [RelayCommand]
        private void StartShowHideUpdates()
        {
            this.RunTool(this.systemTools.StartShowHideUpdates);
        }

        [RelayCommand]
        private void InstallNetFx3()
        {
            if (this.dialogService.Confirm(Loc.Get("Tools_NetFx3"), Loc.Get("Tools_NetFx3_Question"), Loc.Get("Tools_Install")))
                this.RunTool(this.systemTools.InstallNetFx3);
        }

        [RelayCommand]
        private void OpenProgramsAndFeatures()
        {
            this.RunTool(this.systemTools.OpenProgramsAndFeatures);
        }

        [RelayCommand]
        private void OpenSystemRecovery()
        {
            this.RunTool(this.systemTools.OpenSystemRecovery);
        }

        [RelayCommand]
        private void ShowAbout()
        {
            // The string table keeps line breaks as \n.
            var text = Loc.Format("About_Text", AppVersion).Replace("\\n", Environment.NewLine, StringComparison.Ordinal);
            var licences = Loc.Get("About_Licences").Replace("\\n", Environment.NewLine, StringComparison.Ordinal);
            this.dialogService.ShowInfo(Loc.Get("About_Title"), text, licences);
        }

        /// <summary>
        /// BCU Help → Open help: the local help page in the UI language, or in English when there is none.
        /// </summary>
        [RelayCommand]
        private void OpenHelp()
        {
            var folder = Path.Combine(AppContext.BaseDirectory, "Help");
            var page = Path.Combine(folder, "Help." + AppLanguageInfo.Of(this.Settings.Language).Code + ".html");

            if (!File.Exists(page))
                page = Path.Combine(folder, "Help.en.html");

            if (File.Exists(page))
                this.TryRun(() => this.shellService.StartFile(page));
        }

        [RelayCommand]
        private void OpenLogsFolder()
        {
            Directory.CreateDirectory(this.appPaths.LogsDirectory);
            this.shellService.OpenFolder(this.appPaths.LogsDirectory);
        }

        /// <summary>
        /// Default settings are written when the window closes (so nothing saves the current ones over them), then the
        /// app starts again.
        /// </summary>
        [RelayCommand]
        private void ResetAllSettings()
        {
            if (!this.dialogService.Confirm(Loc.Get("Help_ResetSettings"), Loc.Get("Help_ResetSettings_Question"), Loc.Get("Reset"), dangerous: true))
                return;

            this.resetSettingsOnClose = true;
            this.RestartRequested?.Invoke(this, EventArgs.Empty);
            this.resetSettingsOnClose = false;
        }

        [RelayCommand]
        private void UninstallThisApp()
        {
            if (!this.CanUninstallThisApp)
                return;

            if (!this.dialogService.Confirm(Loc.Get("Help_UninstallSelf"), Loc.Get("Help_UninstallSelf_Question"), Loc.Get("Uninstall"), dangerous: true))
                return;

            Process.Start(new ProcessStartInfo(this.appPaths.SelfUninstallerPath) { UseShellExecute = true });
            this.ExitRequested?.Invoke(this, EventArgs.Empty);
        }

        private void RunTool(Action start)
        {
            try
            {
                start();
            }
            catch (Exception ex) when (ex is IOException or System.ComponentModel.Win32Exception or InvalidOperationException)
            {
                this.dialogService.ShowError(Loc.Get("Error_Title"), ex.Message);
            }
        }
    }
}