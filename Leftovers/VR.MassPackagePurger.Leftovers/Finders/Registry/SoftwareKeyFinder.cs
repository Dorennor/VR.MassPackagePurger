/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Common.RegistryKeys;
using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.Leftovers.Search;

namespace VR.MassPackagePurger.Leftovers.Finders.Registry
{
    /// <summary>
    /// Keys below SOFTWARE that carry the app's name or point to its folder, three levels deep.
    /// </summary>
    internal sealed class SoftwareKeyFinder : ILeftoverFinder
    {
        private const int DeepestLevel = 2;

        private readonly IReadOnlyList<string> roots;

        /// <param name="roots">Keys that mirror each other: what belongs to the app in one belongs to it in all.</param>
        public SoftwareKeyFinder(IReadOnlyList<string> roots)
        {
            this.roots = roots;
        }

        /// <summary>
        /// SOFTWARE of the machine and the user, each also for 32-bit programs and for writes Windows redirected.
        /// </summary>
        public static IReadOnlyList<string> DefaultRoots =>
        [
            @"HKEY_LOCAL_MACHINE\SOFTWARE",
            @"HKEY_CURRENT_USER\SOFTWARE",
            @"HKEY_CURRENT_USER\SOFTWARE\Classes\VirtualStore\MACHINE\SOFTWARE",
            @"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\VirtualStore\MACHINE\SOFTWARE",
            @"HKEY_LOCAL_MACHINE\SOFTWARE\Wow6432Node",
            @"HKEY_CURRENT_USER\SOFTWARE\Wow6432Node",
            @"HKEY_CURRENT_USER\SOFTWARE\Classes\VirtualStore\MACHINE\SOFTWARE\Wow6432Node",
            @"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\VirtualStore\MACHINE\SOFTWARE\Wow6432Node",
        ];

        public LeftoverCategory Category => LeftoverCategory.Registry;

        public Func<LeftoverApp, IEnumerable<Leftover>> Prepare(SearchContext context)
        {
            var nodes = this.roots.Select(root => new SoftwareKeyNode(root, DeepestLevel + 1)).ToList();

            return app =>
            {
                var found = new Dictionary<string, RegistryKeyLeftover>(StringComparer.OrdinalIgnoreCase);
                var location = FolderPath.Normalize(app.InstallLocation);

                foreach (var root in nodes)
                    this.Find(context, app, location, root, [], found);

                this.AddMirrored(app, found);

                return found.Values;
            };
        }

        private void Find(SearchContext context, LeftoverApp app, string? location, SoftwareKeyNode parent, IReadOnlyList<string> parentNames,
            Dictionary<string, RegistryKeyLeftover> found)
        {
            var level = parentNames.Count;

            foreach (var key in parent.Children)
            {
                IReadOnlyList<string> names = [.. parentNames, key.Name];
                var records = new List<ScoreRecord>(NameScorer.Score(app, context.FolderNames.Find(app), key.Name, parent.Path, level));
                var isOwnVersion = context.Owners.IsOwnVersion(app, key.Name, parentNames);

                if (isOwnVersion)
                    records.Add(Scores.VersionFolder);

                if (key.Folders.Any(folder => FolderPath.IsInside(location, folder)))
                    records.Add(Scores.PointsToApp);

                if (records.Count > 0)
                {
                    var leftover = new RegistryKeyLeftover(key.Path, app, this.Category);
                    leftover.Score.Add(records);
                    NameScorer.LowerSimilarNames(app, context.Installed, [new(leftover, key.Name)]);

                    // A key that points to the app's folder is the app's, whatever it is called
                    if (!isOwnVersion && !records.Contains(Scores.PointsToApp))
                        context.Owners.Rate(app, leftover, names);

                    if (context.FindOtherWithPlace(app, key.Path) is { } other)
                        leftover.Score.Add(Scores.SharedWithOther with { Detail = other.Name });

                    found[key.Path] = leftover;
                }

                if (level < DeepestLevel)
                    this.Find(context, app, location, key, names, found);
            }
        }

        /// <summary>
        /// The same key in the other roots gets the same score.
        /// </summary>
        private void AddMirrored(LeftoverApp app, Dictionary<string, RegistryKeyLeftover> found)
        {
            foreach (var leftover in found.Values.ToList())
            {
                // The longest: a root may lie inside another
                var root = this.roots.Where(root => leftover.KeyPath.StartsWith(root + '\\', StringComparison.OrdinalIgnoreCase)).MaxBy(root => root.Length)!;
                var subKey = leftover.KeyPath[(root.Length + 1)..];

                foreach (var other in this.roots.Where(other => other != root))
                {
                    var path = $"{other}\\{subKey}";

                    if (!found.TryGetValue(path, out var mirrored))
                    {
                        if (!RegistryPath.Exists(path))
                            continue;

                        mirrored = new(path, app, this.Category);
                        found.Add(path, mirrored);
                    }

                    mirrored.Score.Add(leftover.Score.Records);
                }
            }
        }
    }
}
