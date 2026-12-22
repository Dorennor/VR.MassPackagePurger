/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using VR.MassPackagePurger.Apps.Details.Icons;
using VR.MassPackagePurger.Common.Processes;

namespace VR.MassPackagePurger.Apps.Sources.Scoop
{
    /// <summary>
    /// Scoop itself and the apps it installed.
    /// </summary>
    internal sealed class ScoopSource : IAppSource
    {
        private readonly IProcessOutput processes;
        private readonly Func<ScoopInstallation?> find;

        public ScoopSource(IProcessOutput processes)
            : this(processes, ScoopFinder.Find)
        {
        }

        public ScoopSource(IProcessOutput processes, Func<ScoopInstallation?> find)
        {
            this.processes = processes;
            this.find = find;
        }

        public AppSourceKind Kind => AppSourceKind.Scoop;

        public IReadOnlyList<AppEntry> Read()
        {
            if (this.find() is not { } scoop)
                return [];

            var export = scoop.CreateCommand("export");
            var apps = ScoopList.Parse(this.processes.Read(export.FileName, export.Arguments));

            return [CreateScoop(scoop), .. apps.Select(app => CreateApp(app, scoop))];
        }

        private static AppEntry CreateScoop(ScoopInstallation scoop)
        {
            return new()
            {
                RawDisplayName = "Scoop",
                Comment = "Automated program installer",
                AboutUrl = "https://github.com/ScoopInstaller/Scoop",
                RatingId = "Scoop",
                InstallLocation = scoop.Folder,
                UninstallString = scoop.CreateCommand("uninstall scoop").ToString(),
                UninstallerKind = UninstallerType.PowerShell,
                ExtraLeftoverFolders = { scoop.GlobalFolder },
            };
        }

        private static AppEntry CreateApp(ScoopApp found, ScoopInstallation scoop)
        {
            var root = scoop.Folder;
            var arguments = "uninstall " + found.Name;

            if (found.IsGlobal)
            {
                root = scoop.GlobalFolder;
                arguments += " --global";
            }

            var app = new AppEntry
            {
                RawDisplayName = found.Name,
                DisplayVersion = VersionText.Clean(found.Version),
                RatingId = "Scoop " + found.Name,
                InstallDate = found.InstallDate,
                UninstallString = scoop.CreateCommand(arguments).ToString(),
                UninstallerKind = UninstallerType.PowerShell,
            };

            var folder = Path.Combine(root, "apps", found.Name);

            if (!Directory.Exists(folder))
                return app;

            var files = new ScoopAppFolder(folder);
            app.InstallLocation = folder;
            app.AboutUrl = files.Homepage;
            app.SortedExecutables = [.. files.GetPrograms(found.Name)];
            app.IconBitmap = files.GetIconFiles().Select(AppIcon.TryRead).FirstOrDefault(icon => icon is not null);

            return app;
        }
    }
}
