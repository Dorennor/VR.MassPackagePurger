/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Text.RegularExpressions;

using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.Leftovers.Search;
using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Leftovers.Finders
{
    /// <summary>
    /// Shortcuts to the app in the Start menu and on the desktop.
    /// </summary>
    internal sealed class ShortcutFinder : ILeftoverFinder
    {
        private readonly IReadOnlyList<KeyValuePair<string, SearchOption>> places;

        /// <param name="places">Folders, and whether their subfolders count.</param>
        public ShortcutFinder(IReadOnlyList<KeyValuePair<string, SearchOption>> places)
        {
            this.places = places;
        }

        public static IReadOnlyList<KeyValuePair<string, SearchOption>> DefaultPlaces =>
        [
            new(WindowsFolders.Programs, SearchOption.AllDirectories),
            new(WindowsFolders.CommonPrograms, SearchOption.AllDirectories),
            new(WindowsFolders.Desktop, SearchOption.TopDirectoryOnly),
            new(WindowsFolders.CommonDesktop, SearchOption.TopDirectoryOnly),
        ];

        public LeftoverCategory Category => LeftoverCategory.Shortcut;

        public Func<LeftoverApp, IEnumerable<Leftover>> Prepare(SearchContext context)
        {
            var links = this.ReadLinks();

            return app => this.Find(context, app, links);
        }

        private IEnumerable<Leftover> Find(SearchContext context, LeftoverApp app, IReadOnlyList<KeyValuePair<string, string>> links)
        {
            foreach (var (link, target) in links)
            {
                var leftover = new FileSystemLeftover(new FileInfo(link), app, this.Category);

                if (IsInside(app.InstallLocation, target) || app.Installer != InstallerKind.Steam && IsInside(app.UninstallerFile, target))
                    leftover.Score.Add(Scores.PointsToApp);
                else if (!PointsNearby(app, target))
                    continue;

                if (IsShared(context, app, target))
                    leftover.Score.Add(Scores.FolderStillUsed);

                leftover.Score.Add(NameScorer.Score(app, Path.GetFileNameWithoutExtension(link)));

                if (leftover.Score.Records.Count > 0)
                    yield return leftover;
            }
        }

        /// <summary>
        /// Into the uninstaller's folder, or to the game through Steam: only a fitting name makes it a leftover.
        /// </summary>
        private static bool PointsNearby(LeftoverApp app, string target)
        {
            if (app.Installer != InstallerKind.Steam)
                return IsInside(app.UninstallerLocation, target);

            return !string.IsNullOrEmpty(app.SteamAppId)
                && target.Contains("steam", StringComparison.OrdinalIgnoreCase)
                && Regex.IsMatch(target, $@"(?<!\d){Regex.Escape(app.SteamAppId)}(?!\d)");
        }

        /// <summary>
        /// Another app has the same folder or uninstaller the shortcut points to.
        /// </summary>
        private static bool IsShared(SearchContext context, LeftoverApp app, string target)
        {
            Func<LeftoverApp, string?>[] places = [other => other.InstallLocation, other => other.UninstallerFile, other => other.UninstallerLocation];

            return places.Any(getPlace => IsInside(getPlace(app), target)
                && context.GetOthers(app).Any(other => string.Equals(FolderPath.Normalize(getPlace(other)), FolderPath.Normalize(getPlace(app)), StringComparison.OrdinalIgnoreCase)));
        }

        private static bool IsInside(string? folder, string target)
        {
            return FolderPath.IsInside(FolderPath.Normalize(folder), target);
        }

        private List<KeyValuePair<string, string>> ReadLinks()
        {
            var links = new List<KeyValuePair<string, string>>();

            foreach (var (folder, depth) in this.places.Where(place => Directory.Exists(place.Key)))
            {
                var options = new EnumerationOptions
                {
                    IgnoreInaccessible = true,
                    AttributesToSkip = 0,
                    RecurseSubdirectories = depth == SearchOption.AllDirectories,
                };

                foreach (var link in Directory.EnumerateFiles(folder, "*.lnk", options))
                {
                    var target = FolderPath.Normalize(Shortcut.ResolveTarget(link));

                    if (target is not null && !FolderPath.IsInside(WindowsFolders.WindowsDirectory, target))
                        links.Add(new(link, target));
                }
            }

            return links;
        }
    }
}
