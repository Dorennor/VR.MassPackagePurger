/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.Leftovers.Search;

namespace VR.MassPackagePurger.Leftovers.Finders
{
    /// <summary>
    /// The folder the app was installed to, the uninstaller itself, and the folders the app's source named.
    /// </summary>
    internal sealed class InstallLocationFinder : ILeftoverFinder
    {
        private const string WindowsInstallerFile = "msiexec.exe";

        public LeftoverCategory Category => LeftoverCategory.Files;

        public Func<LeftoverApp, IEnumerable<Leftover>> Prepare(SearchContext context)
        {
            return app => this.Find(context, app);
        }

        private IEnumerable<Leftover> Find(SearchContext context, LeftoverApp app)
        {
            if (Directory.Exists(app.InstallLocation))
            {
                var leftover = this.Create(app, new DirectoryInfo(app.InstallLocation), context.IsFolderUsed(FolderPath.Normalize(app.InstallLocation), app));

                if (app.Installer == InstallerKind.StoreApp)
                    leftover.Score.Add(Scores.StoreApp);

                yield return leftover;
            }

            if (FindUninstaller(app) is { } uninstaller)
                yield return this.Create(app, uninstaller, uninstaller is DirectoryInfo && context.IsFolderUsed(uninstaller.FullName, app));

            foreach (var folder in app.ExtraFolders.Where(Directory.Exists))
            {
                var leftover = this.Create(app, new DirectoryInfo(folder), false);
                leftover.Score.Add(Scores.FromSource);

                yield return leftover;
            }
        }

        private static FileSystemInfo? FindUninstaller(LeftoverApp app)
        {
            if (!File.Exists(app.UninstallerFile))
                return null;

            var file = new FileInfo(app.UninstallerFile);

            switch (app.Installer)
            {
                // Its folder holds nothing but the uninstaller
                case InstallerKind.InstallShield:
                    return file.Directory;

                case InstallerKind.SingleFile:
                    return file;

                case InstallerKind.WindowsInstaller:
                    if (file.Name.Equals(WindowsInstallerFile, StringComparison.OrdinalIgnoreCase) || file.Attributes.HasFlag(FileAttributes.System))
                        return null;

                    return file;

                default:
                    return null;
            }
        }

        private FileSystemLeftover Create(LeftoverApp app, FileSystemInfo item, bool isUsed)
        {
            var leftover = new FileSystemLeftover(item, app, this.Category);
            leftover.Score.Add(Scores.PointsToApp);

            if (isUsed)
                leftover.Score.Add(Scores.FolderStillUsed);

            return leftover;
        }
    }
}
