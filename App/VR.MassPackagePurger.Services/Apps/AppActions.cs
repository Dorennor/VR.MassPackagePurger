using System.Diagnostics;

using VR.MassPackagePurger.Common.Commands;
using VR.MassPackagePurger.Common.Processes;
using VR.MassPackagePurger.Common.RegistryKeys;
using VR.MassPackagePurger.Interfaces.Apps;
using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Uninstall;

namespace VR.MassPackagePurger.Services.Apps
{
    public class AppActions : IAppActions
    {
        private readonly IProcessRunner processes;

        public AppActions(IProcessRunner processes)
        {
            this.processes = processes;
        }

        public void Modify(InstalledApp app)
        {
            if (string.IsNullOrEmpty(app.ModifyPath))
                throw new InvalidOperationException("The app has no modify command.");

            var command = ProgramCommand.Parse(app.ModifyPath);
            using var process = this.processes.Start(new ProcessStartInfo(command.FileName, command.Arguments ?? string.Empty)
            {
                UseShellExecute = true,
            });
        }

        public void RunMsiExec(InstalledApp app, MsiAction action)
        {
            if (string.IsNullOrEmpty(app.ProductCode))
                throw new InvalidOperationException("The app has no MSI product code.");

            string arguments;
            switch (action)
            {
                case MsiAction.Configure:
                    arguments = "/I" + app.ProductCode;
                    break;

                case MsiAction.Uninstall:
                    arguments = "/X" + app.ProductCode;
                    break;

                case MsiAction.QuietUninstall:
                    arguments = "/X" + app.ProductCode + " /qb";
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(action), action, null);
            }

            using var process = this.processes.Start(new ProcessStartInfo("msiexec.exe", arguments) { UseShellExecute = true });
        }

        public bool Rename(InstalledApp app, string newName)
        {
            var name = newName.Trim();

            if (!app.IsRegistered || name.Length == 0 || name.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
                return false;

            using var key = RegistryPath.Open(app.RegistryPath, true);

            if (key is null)
                return false;

            key.SetValue("DisplayName", name);

            return true;
        }

        public void DeleteRegistryKey(InstalledApp app)
        {
            if (!app.IsRegistered || string.IsNullOrEmpty(app.RegistryPath))
                return;

            RegistryPath.Delete(app.RegistryPath);
        }

        public bool ExportRegistry(string fileName, IEnumerable<InstalledApp> apps)
        {
            var paths = apps.Where(app => app.IsRegistered && !string.IsNullOrEmpty(app.RegistryPath))
                .Select(app => app.RegistryPath)
                .ToList();

            if (paths.Count == 0)
                return false;

            return RegistryFile.Export(fileName, paths);
        }

        public int DisableAutostart(IEnumerable<InstalledApp> apps)
        {
            var count = 0;

            foreach (var app in apps)
            {
                if (app.Entry.StartupEntries is not { } entries)
                    continue;

                foreach (var entry in entries.Where(entry => entry.Exists()))
                {
                    // It may have been switched since the scan
                    entry.Refresh();

                    if (!entry.IsEnabled)
                        continue;

                    entry.SetEnabled(false);
                    count++;
                }
            }

            return count;
        }

        public IReadOnlyList<string> GetExecutables(InstalledApp app)
        {
            return [.. app.Entry.GetSortedExecutables().Where(File.Exists)];
        }

        public IReadOnlyList<string> GetOwnershipFolders(IEnumerable<InstalledApp> apps)
        {
            var folders = apps.SelectMany(app => new[] { app.InstallLocation, app.UninstallerLocation })
                .Where(folder => !string.IsNullOrWhiteSpace(folder) && Directory.Exists(folder))
                .DistinctBy(folder => folder.TrimEnd('\\'), StringComparer.OrdinalIgnoreCase)
                .Order(StringComparer.OrdinalIgnoreCase);

            return [.. folders];
        }

        public void TakeOwnership(string folder)
        {
            var arguments = $"/c takeown /f \"{folder}\" && icacls \"{folder}\" /grant *S-1-5-32-544:F && pause";

            using var process = this.processes.Start(new ProcessStartInfo("cmd.exe", arguments) { UseShellExecute = true });
        }
    }
}