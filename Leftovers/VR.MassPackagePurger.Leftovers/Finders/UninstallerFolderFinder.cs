/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Security;

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.Leftovers.Search;
using VR.MassPackagePurger.Logging;

namespace VR.MassPackagePurger.Leftovers.Finders
{
    /// <summary>
    /// The uninstaller's folder in Program Files, or the files Windows Installer keeps for the product.
    /// </summary>
    internal sealed class UninstallerFolderFinder : ILeftoverFinder
    {
        public LeftoverCategory Category => LeftoverCategory.UninstallerFolder;

        public Func<LeftoverApp, IEnumerable<Leftover>> Prepare(SearchContext context)
        {
            return app => this.Find(context, app).Select(item =>
            {
                var leftover = new FileSystemLeftover(item, app, this.Category);
                leftover.Score.Add(Scores.PointsToApp);

                return leftover;
            });
        }

        private IReadOnlyList<FileSystemInfo> Find(SearchContext context, LeftoverApp app)
        {
            if (FolderPath.Normalize(app.UninstallerLocation) is not { } location || !Directory.Exists(location))
                return [];

            var folder = new DirectoryInfo(location);

            if (context.Folders.ProgramFiles.Any(root => FolderPath.IsInside(root, location)))
            {
                if (context.IsFolderUsed(location, app))
                    return [];

                return [folder];
            }

            if (app.Installer != InstallerKind.WindowsInstaller || app.ProductCode == Guid.Empty)
                return [];

            try
            {
                return folder.GetFileSystemInfos($"*{app.ProductCode}*");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
            {
                AppLog.For(typeof(UninstallerFolderFinder)).LogDebug("{Folder} can't be searched: {Reason}", location, ex.Message);

                return [];
            }
        }
    }
}
