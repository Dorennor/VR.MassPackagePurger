using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Common.Commands;
using VR.MassPackagePurger.Common.Processes;
using VR.MassPackagePurger.Interfaces.Startup;
using VR.MassPackagePurger.Logging;
using VR.MassPackagePurger.Models.Startup;
using VR.MassPackagePurger.Startup;
using VR.MassPackagePurger.Startup.RunEntries;

namespace VR.MassPackagePurger.Services.Startup
{
    public class StartupService : IStartupService
    {
        private readonly IProcessRunner processes;
        private readonly IReadOnlyList<IStartupSource> sources;
        private readonly IStartupDefinitions definitions;
        private readonly ILogger<StartupService> logger;

        public StartupService(IProcessRunner processes, IEnumerable<IStartupSource> sources, IStartupDefinitions definitions, ILogger<StartupService> logger)
        {
            this.logger = logger;
            this.processes = processes;
            this.sources = [.. sources];
            this.definitions = definitions;
        }

        public Task<IReadOnlyList<StartupItem>> LoadAsync()
        {
            return Task.Run<IReadOnlyList<StartupItem>>(() =>
            {
                var items = this.sources.SelectMany(this.Read)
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
            item.Entry.SetEnabled(enabled);
        }

        public void Delete(StartupItem item)
        {
            item.Entry.Delete();
        }

        public void SetAllUsers(StartupItem item, bool allUsers)
        {
            if (item.Entry is RunEntry entry)
                entry.SetAllUsers(allUsers);
        }

        public void MoveToRegistry(StartupItem item)
        {
            if (item.Entry is RunEntry entry)
                entry.MoveToRegistry();
        }

        public void CreateBackup(StartupItem item, string folder)
        {
            item.Entry.Backup(folder);
        }

        public void OpenDefinitions(IReadOnlyList<StartupItem> items)
        {
            this.definitions.Open([.. items.Select(item => item.Entry)]);
        }

        public void RunCommand(StartupItem item)
        {
            var start = ProgramCommand.Parse(item.Command).ToStartInfo();
            start.UseShellExecute = true;
            using var process = this.processes.Start(start);
        }

        /// <summary>
        /// One source that can't be read must not hide the others.
        /// </summary>
        private IReadOnlyList<StartupEntry> Read(IStartupSource source)
        {
            try
            {
                return source.Read();
            }
            catch (Exception ex)
            {
                this.logger.LogSkippedPart(source.Kind.ToString(), ex);

                return [];
            }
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