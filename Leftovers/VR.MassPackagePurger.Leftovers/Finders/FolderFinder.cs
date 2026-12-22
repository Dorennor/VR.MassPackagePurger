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

            return app => roots.SelectMany(root => this.Find(context, app, root, []));
        }

        private List<FileSystemLeftover> Find(SearchContext context, LeftoverApp app, FolderNode parent, IReadOnlyList<string> parentNames)
        {
            var level = parentNames.Count;
            var siblings = new List<KeyValuePair<Leftover, string>>();
            var found = new List<FileSystemLeftover>();

            foreach (var folder in parent.Children)
            {
                IReadOnlyList<string> names = [.. parentNames, folder.Folder.Name];
                var leftover = this.Rate(context, app, folder, parent, level);

                if (leftover is null && this.RateVersion(context, app, folder, parentNames) is { } version)
                {
                    found.Add(version);

                    continue;
                }

                if (leftover is not null)
                {
                    context.Owners.Rate(app, leftover, [.. parentNames, folder.Name]);
                    siblings.Add(new(leftover, folder.Name));
                    found.Add(leftover);
                }

                if (level == DeepestLevel)
                    continue;

                // Its folders are named after apps as if they were in AppData itself
                if (EngineFolders.IsOne(names))
                    names = [];

                var inside = this.Find(context, app, folder, names);
                found.AddRange(inside);

                if (leftover is not null && WillBeEmpty(folder, inside))
                    leftover.Score.Add(Scores.AllSubfoldersMatched);
            }

            NameScorer.LowerSimilarNames(app, context.Installed, siblings);

            return found;
        }

        /// <summary>
        /// "Blender\4.2" when another version of Blender stays: only the folder of the removed version is the app's.
        /// </summary>
        private FileSystemLeftover? RateVersion(SearchContext context, LeftoverApp app, FolderNode folder, IReadOnlyList<string> parentNames)
        {
            if (!context.Owners.IsOwnVersion(app, folder.Folder.Name, parentNames))
                return null;

            var leftover = new FileSystemLeftover(folder.Folder, app, this.Category);
            leftover.Score.Add(Scores.VersionFolder);

            if (context.IsFolderUsed(folder.Folder.FullName, app))
                leftover.Score.Add(Scores.FolderStillUsed);

            return leftover;
        }

        /// <summary>
        /// Everything in it is surely the app's.
        /// </summary>
        private static bool WillBeEmpty(FolderNode folder, List<FileSystemLeftover> inside)
        {
            return !folder.HasOtherContent && folder.Children.All(child => inside.Any(leftover => ReferenceEquals(leftover.Item, child.Folder) && leftover.Score.Confidence >= LeftoverConfidence.Good));
        }

        private FileSystemLeftover? Rate(SearchContext context, LeftoverApp app, FolderNode folder, FolderNode parent, int level)
        {
            if (folder.IsKnown)
                return null;

            var records = NameScorer.Score(app, context.FolderNames.Find(app), folder.Name, parent.Folder.FullName, level);
            var isNamedAsProgram = level == 0 && app.ProgramNames.Contains(NameKey.Create(folder.Folder.Name));

            if (isNamedAsProgram && !records.Contains(Scores.ExactName))
                records = [.. records, Scores.NamedAsProgram];

            if (!records.Any(record => record.Change > 0))
                return null;

            var leftover = new FileSystemLeftover(folder.Folder, app, this.Category);
            leftover.Score.Add(records);

            if (isNamedAsProgram && !records.Contains(Scores.ExactName) && context.Owners.FindByProgram(folder.Folder.Name, app) is { } sameProgram)
                leftover.Score.Add(Scores.BelongsToOther with { Detail = sameProgram.Name });

            if (GenericNames.Contains(folder.Name, StringComparer.OrdinalIgnoreCase))
                leftover.Score.Add(Scores.GenericName);

            if (context.FindOtherWithPlace(app, folder.Folder.FullName) is { } other)
                leftover.Score.Add(Scores.SharedWithOther with { Detail = other.Name });

            if (context.IsFolderUsed(folder.Folder.FullName, app))
                leftover.Score.Add(Scores.FolderStillUsed);

            return leftover;
        }
    }
}