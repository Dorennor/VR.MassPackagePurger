/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.Leftovers.Search;

namespace VR.MassPackagePurger.Leftovers.Finders
{
    /// <summary>
    /// Folders named after the app in Program Files, AppData, ProgramData and the Start menu, three levels deep.
    /// </summary>
    internal sealed class FolderFinder : ILeftoverFinder
    {
        private const int DeepestLevel = 2;

        /// <summary>
        /// Names that say little about the app.
        /// </summary>
        internal static readonly IReadOnlyList<string> GenericNames = ["install", "settings", "config", "configuration", "users", "data"];

        public LeftoverCategory Category => LeftoverCategory.Files;

        public Func<LeftoverApp, IEnumerable<Leftover>> Prepare(SearchContext context)
        {
            var roots = context.Folders.Data
                .Concat(context.Folders.ProgramFiles)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(folder => new FolderNode(new(folder)))
                .ToList();

            return app => roots.SelectMany(root => this.Find(context, app, root, 0));
        }

        private List<FileSystemLeftover> Find(SearchContext context, LeftoverApp app, FolderNode parent, int level)
        {
            var siblings = new List<KeyValuePair<Leftover, string>>();
            var found = new List<FileSystemLeftover>();

            foreach (var folder in parent.Children)
            {
                var leftover = this.Rate(context, app, folder, parent, level);

                if (leftover is not null)
                {
                    siblings.Add(new(leftover, folder.Name));
                    found.Add(leftover);
                }

                if (level == DeepestLevel)
                    continue;

                var inside = this.Find(context, app, folder, level + 1);
                found.AddRange(inside);

                if (leftover is not null && WillBeEmpty(folder, inside))
                    leftover.Score.Add(Scores.AllSubfoldersMatched);
            }

            NameScorer.LowerSimilarNames(app, context.Installed, siblings);

            return found;
        }

        private static bool WillBeEmpty(FolderNode folder, List<FileSystemLeftover> inside)
        {
            return !folder.HasOtherContent && folder.Children.All(child => inside.Any(leftover => ReferenceEquals(leftover.Item, child.Folder)));
        }

        private FileSystemLeftover? Rate(SearchContext context, LeftoverApp app, FolderNode folder, FolderNode parent, int level)
        {
            if (folder.IsKnown)
                return null;

            var records = NameScorer.Score(app, folder.Name, parent.Folder.FullName, level);

            if (!records.Any(record => record.Change > 0))
                return null;

            var leftover = new FileSystemLeftover(folder.Folder, app, this.Category);
            leftover.Score.Add(records);

            if (GenericNames.Contains(folder.Name, StringComparer.OrdinalIgnoreCase))
                leftover.Score.Add(Scores.GenericName);

            if (context.IsFolderUsed(folder.Folder.FullName, app))
                leftover.Score.Add(Scores.FolderStillUsed);

            return leftover;
        }
    }
}
