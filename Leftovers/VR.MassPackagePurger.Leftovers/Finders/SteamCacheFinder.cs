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
    /// The game's folders in the download, shader and temp folders of its Steam library.
    /// </summary>
    internal sealed class SteamCacheFinder : ILeftoverFinder
    {
        private const string GamesFolder = "common";

        private static readonly string[] CacheFolders = ["downloading", "shadercache", "temp"];

        public LeftoverCategory Category => LeftoverCategory.SteamCache;

        public Func<LeftoverApp, IEnumerable<Leftover>> Prepare(SearchContext context)
        {
            return this.Find;
        }

        private IEnumerable<Leftover> Find(LeftoverApp app)
        {
            if (string.IsNullOrEmpty(app.SteamAppId) || FolderPath.Normalize(app.InstallLocation) is not { } location)
                yield break;

            var games = new DirectoryInfo(location).Parent;

            // The game's own folder is gone after the uninstall; the library stays
            if (games?.Parent is null || !games.Name.Equals(GamesFolder, StringComparison.OrdinalIgnoreCase))
                yield break;

            foreach (var name in CacheFolders)
            {
                var folder = new DirectoryInfo(Path.Combine(games.Parent.FullName, name, app.SteamAppId));

                if (!folder.Exists)
                    continue;

                var leftover = new FileSystemLeftover(folder, app, this.Category);
                leftover.Score.Add(Scores.PointsToApp, Scores.FromSource);

                yield return leftover;
            }
        }
    }
}
