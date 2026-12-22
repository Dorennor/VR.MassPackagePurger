/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.ComponentModel;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Common.Files;
using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Common.Processes;

namespace VR.MassPackagePurger.Uninstall
{
    /// <summary>
    /// Everything that works on one uninstall: the uninstaller, what it starts, and new programs from the app's folder.
    /// Programs that ran before are never watched, so they are never ended either.
    /// </summary>
    internal sealed class ProcessWatch
    {
        private const string WindowsInstaller = "msiexec";

        /// <summary>
        /// Uninstallers open a farewell page in the browser or a folder; nobody waits for those.
        /// </summary>
        private static readonly Lazy<HashSet<string>> IgnoredNames = new(GetIgnoredNames);

        private readonly IProcessRunner processes;
        private readonly AppEntry app;
        private readonly string? folder;
        private readonly HashSet<int> earlierIds;
        private List<IRunningProcess> watched = [];

        /// <summary>
        /// To be created before the uninstaller starts.
        /// </summary>
        public ProcessWatch(IProcessRunner processes, AppEntry app)
        {
            this.processes = processes;
            this.app = app;
            this.folder = FolderPath.Normalize(app.InstallLocation);
            this.earlierIds = [.. processes.GetProcesses().Select(process => process.Id)];
        }

        public IReadOnlyList<IRunningProcess> Running => this.watched;

        public void Add(IRunningProcess process)
        {
            this.watched.Add(process);
        }

        /// <summary>
        /// False when nothing works on the uninstall any more.
        /// </summary>
        public bool Refresh()
        {
            var found = this.watched.Concat(this.watched.SelectMany(process => process.GetChildren()));

            // Its service does the work and starts the package's own programs.
            if (this.app.UninstallerKind == UninstallerType.Msiexec)
                found = found.Concat(this.processes.GetProcessesByName(WindowsInstaller).SelectMany(process => process.GetChildren()));

            this.watched = [.. found.DistinctBy(process => process.Id).Where(this.IsWorking)];

            if (this.watched.Count == 0 && this.folder is not null)
                this.watched = [.. this.processes.GetProcesses().Where(process => this.IsWorking(process) && this.IsFromFolder(process))];

            return this.watched.Count > 0;
        }

        /// <summary>
        /// Ids of the watched programs that show a window.
        /// </summary>
        public IReadOnlyList<int> GetIdsWithWindow()
        {
            return [.. this.watched.Where(process => Try(() => process.HasWindow)).Select(process => process.Id)];
        }

        public void KillAll()
        {
            var targets = this.watched.ToList();

            if (this.app.UninstallerKind == UninstallerType.Msiexec)
                targets.AddRange(this.processes.GetProcessesByName(WindowsInstaller));

            foreach (var process in targets)
            {
                Try(() =>
                {
                    process.Kill();

                    return true;
                });
            }
        }

        /// <summary>
        /// The folder in a command line must end there: "C:\Apps\Studio Two" does not belong to "C:\Apps\Studio".
        /// </summary>
        internal static bool NamesFolder(string commandLine, string folder)
        {
            for (var index = commandLine.IndexOf(folder, StringComparison.OrdinalIgnoreCase); index >= 0;
                index = commandLine.IndexOf(folder, index + 1, StringComparison.OrdinalIgnoreCase))
            {
                var end = index + folder.Length;

                if (end == commandLine.Length || commandLine[end] is '\\' or '/' or '"')
                    return true;
            }

            return false;
        }

        private static HashSet<string> GetIgnoredNames()
        {
            var names = WebBrowsers.GetInstalled().Select(path => Path.GetFileNameWithoutExtension(path.Trim('"')));

            return new(names.Append("explorer").Where(name => name.Length > 0), StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// False when the process is gone or may not be read.
        /// </summary>
        private static bool Try(Func<bool> read)
        {
            try
            {
                return read();
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
            {
                return false;
            }
        }

        private bool IsWorking(IRunningProcess process)
        {
            return !this.earlierIds.Contains(process.Id) && Try(() => !process.HasExited && !IgnoredNames.Value.Contains(process.Name));
        }

        private bool IsFromFolder(IRunningProcess process)
        {
            return Try(() => FolderPath.IsInside(this.folder, FolderPath.Normalize(process.FilePath))) || Try(() => NamesFolder(process.CommandLine, this.folder!));
        }
    }
}
