using System.IO;
using System.Windows;

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Logging;
using VR.MassPackagePurger.Models;
using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.Models.Storage;
using VR.MassPackagePurger.Services;
using VR.MassPackagePurger.UI.Shared.Helpers;
using VR.MassPackagePurger.UI.Shared.Services;
using VR.MassPackagePurger.ViewModels;
using VR.MassPackagePurger.ViewModels.Helpers;
using VR.MassPackagePurger.ViewModels.Models;

namespace VR.MassPackagePurger.Helpers.FolderRemoval.Host
{
    public partial class App : Application
    {
        private readonly DialogService dialogService = new();
        private readonly FolderRemover remover = new();

        protected override void OnStartup(StartupEventArgs e)
        {
            AppStartup.Register(this);
            base.OnStartup(e);

            var settings = AppStartup.ApplySettings();
            var commandLine = RemovalCommandLine.Parse(e.Args);

            if (commandLine.Folder.Length == 0)
                this.Refuse(commandLine, "FolderRemoval_BadArguments", RemovalExitCodes.BadArguments);
            else if (IsProtected(commandLine.Folder, settings))
                this.Refuse(commandLine, "FolderRemoval_Protected", RemovalExitCodes.DeleteFailed);
            else if (!Directory.Exists(commandLine.Folder))
                this.Refuse(commandLine, "FolderRemoval_Gone", RemovalExitCodes.Success);
            else if (commandLine.IsQuiet)
                this.DeleteQuietly(commandLine.Folder);
            else
                this.ShowWindow(commandLine.Folder);
        }

        private static bool IsProtected(string folder, AppSettings settings)
        {
            return FolderGuard.IsShared(folder) || new ProtectedPaths(settings, new AppPaths(AppContext.BaseDirectory)).IsProtected(folder, out _);
        }

        private static int GetExitCode(FolderRemovalOutcome outcome)
        {
            if (outcome == FolderRemovalOutcome.Deleted)
                return RemovalExitCodes.Success;

            if (outcome == FolderRemovalOutcome.Failed)
                return RemovalExitCodes.DeleteFailed;

            return RemovalExitCodes.Cancelled;
        }

        private void Refuse(RemovalCommandLine commandLine, string textKey, int exitCode)
        {
            if (!commandLine.IsQuiet)
                this.dialogService.ShowInfo(Loc.Get("App_Title"), Loc.Format(textKey, commandLine.Folder));

            this.Shutdown(exitCode);
        }

        private void DeleteQuietly(string folder)
        {
            var failures = this.remover.Delete([folder]);

            foreach (var failure in failures)
                AppLog.For(typeof(App)).LogError("{Path} was not deleted: {Reason}", failure.Path, failure.Reason);

            var exitCode = RemovalExitCodes.Success;

            if (failures.Count > 0)
                exitCode = RemovalExitCodes.DeleteFailed;

            this.Shutdown(exitCode);
        }

        private void ShowWindow(string folder)
        {
            var viewModel = new FolderRemovalViewModel(folder, this.remover, new ShellService(), this.dialogService);
            this.MainWindow = new FolderRemovalWindow(viewModel);
            this.MainWindow.Closed += (_, _) => this.Shutdown(GetExitCode(viewModel.Outcome));
            this.MainWindow.Show();
        }
    }
}
