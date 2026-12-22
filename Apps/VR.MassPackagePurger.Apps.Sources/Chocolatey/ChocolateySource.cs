/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/


using VR.MassPackagePurger.Common.Commands;
using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Common.Processes;

namespace VR.MassPackagePurger.Apps.Sources.Chocolatey
{
    internal sealed class ChocolateySource : IAppSource
    {
        private static readonly Version FirstWithoutRemoteList = new(2, 0, 0);

        private readonly IProcessOutput processes;
        private readonly Func<string?> findProgram;

        public ChocolateySource(IProcessOutput processes)
            : this(processes, () => ProgramFinder.Find("choco.exe"))
        {
        }

        public ChocolateySource(IProcessOutput processes, Func<string?> findProgram)
        {
            this.processes = processes;
            this.findProgram = findProgram;
        }

        public AppSourceKind Kind => AppSourceKind.Chocolatey;

        public IReadOnlyList<AppEntry> Read()
        {
            // Looked up on every scan: it may be gone by now
            if (this.findProgram() is not { Length: > 0 } program)
                return [];

            // "2.4.1-beta" is 2.4.1
            if (!Version.TryParse(this.processes.Read(program, "--version").Trim().Split('-')[0], out var version))
                throw new InvalidDataException("Chocolatey did not tell its version.");

            var arguments = "list -nocolor --detail";

            if (version < FirstWithoutRemoteList)
                arguments = "list -lo -nocolor --detail";

            return [.. ChocolateyList.Parse(this.processes.Read(program, arguments)).Select(package => Create(package, program))];
        }

        private static AppEntry Create(ChocolateyPackage package, string program)
        {
            var app = new AppEntry
            {
                RawDisplayName = package.Get("Title"),
                DisplayVersion = VersionText.Clean(package.Version),
                RatingId = "Choco " + package.Name,
                Comment = package.Get("Summary", "Description", "Tags"),
                AboutUrl = package.Get("Documentation", "Software Site", "Chocolatey Package Source"),
                UninstallerKind = UninstallerType.Chocolatey,
                UninstallString = new ProgramCommand(program, $"uninstall {package.Name} -y -r").ToString(),
            };

            if (package.Name.Equals("chocolatey", StringComparison.OrdinalIgnoreCase))
                app.InstallLocation = GetOwnFolder(program);

            // Only takes the package off Chocolatey's list: the app's uninstaller is gone by then
            app.CleanupCommands.Add(new(program, $"uninstall {package.Name} -y -r -n --skipautouninstaller"));

            return app;
        }

        /// <summary>
        /// choco.exe lies in C:\ProgramData\chocolatey or in its "bin".
        /// </summary>
        private static string? GetOwnFolder(string program)
        {
            var folder = Path.GetDirectoryName(program);

            if ("bin".Equals(Path.GetFileName(folder), StringComparison.OrdinalIgnoreCase))
                return Path.GetDirectoryName(folder);

            return folder;
        }
    }
}
