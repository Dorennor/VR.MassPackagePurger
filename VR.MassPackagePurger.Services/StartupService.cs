using Klocman.Tools;

using UninstallTools.Startup;
using UninstallTools.Startup.Normal;

using VR.MassPackagePurger.Common.Processes;
using VR.MassPackagePurger.Interfaces;
using VR.MassPackagePurger.Models;

namespace VR.MassPackagePurger.Services
{
    public class StartupService : IStartupService
    {
        private readonly IProcessRunner processes;

        public StartupService(IProcessRunner processes)
        {
            this.processes = processes;
        }

        public Task<IReadOnlyList<StartupItem>> LoadAsync()
        {
            return Task.Run<IReadOnlyList<StartupItem>>(() =>
            {
                var items = StartupManager.GetAllStartupItems()
                    .Select(entry => new StartupItem(entry))
                    .OrderBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase)
                    .ToList();

                foreach (var item in items)
                    item.Icon = TryGetIcon(item.CommandFilePath);

                return items;
            });
        }

        public void SetEnabled(StartupItem item, bool enabled)
        {
            item.Entry.Disabled = !enabled;
            item.Refresh();
        }

        public void Delete(StartupItem item)
        {
            item.Entry.Delete();
        }

        public void SetAllUsers(StartupItem item, bool allUsers)
        {
            if (item.Entry is StartupEntry entry)
            {
                entry.AllUsers = allUsers;
                item.Refresh();
            }
        }

        public void MoveToRegistry(StartupItem item)
        {
            if (item.Entry is StartupEntry { IsRegKey: false } entry)
            {
                StartupEntryManager.MoveToRegistry(entry);
                item.Refresh();
            }
        }

        public void CreateBackup(StartupItem item, string folder)
        {
            item.Entry.CreateBackup(folder);
        }

        public void OpenDefinitions(IReadOnlyList<StartupItem> items)
        {
            StartupManager.OpenStartupEntryLocations(items.Select(item => item.Entry));
        }

        public void RunCommand(StartupItem item)
        {
            var start = ProcessTools.SeparateArgsFromCommand(item.Command).ToProcessStartInfo();
            start.UseShellExecute = true;
            using var process = this.processes.Start(start);
        }

        private static System.Drawing.Icon? TryGetIcon(string? path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return null;

            try
            {
                return System.Drawing.Icon.ExtractAssociatedIcon(path);
            }
            catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }
    }
}