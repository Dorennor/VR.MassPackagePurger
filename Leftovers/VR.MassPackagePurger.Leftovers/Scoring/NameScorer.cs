/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/


using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Common.Text;
using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Leftovers.Scoring
{
    /// <summary>
    /// Scores items by their name.
    /// </summary>
    public static class NameScorer
    {
        /// <summary>
        /// How far apart names may drift in the comparison that picks the best of several.
        /// </summary>
        private const int WideOffset = 100;

        /// <summary>
        /// Nothing when the name doesn't fit the app.
        /// </summary>
        /// <param name="parentPath">Folder or key the item is in, null when it says nothing.</param>
        /// <param name="level">Depth below the place searched, 0 for directly in it.</param>
        public static IReadOnlyList<ScoreRecord> Score(LeftoverApp app, string itemName, string? parentPath = null, int level = 0)
        {
            if (NameMatcher.GetDistance(app, itemName) is not { } distance)
                return ScoreShortName(app, itemName, parentPath, level);

            var records = new List<ScoreRecord>();

            if (distance < NameMatcher.Contained)
                records.Add(Scores.ExactName);
            else
                records.Add(Scores.LooseName);

            records.Add(new(2 - level * 2));

            // In its publisher's folder an app with a version may number the format of its settings: "Martin Prikryl\WinSCP 2"
            if (NameMatcher.HasOtherNumber(app, itemName) && !(app.Version is not null && parentPath is not null && level > 0 && IsPublisherFolder(app, parentPath)))
                records.Add(Scores.OtherNumber);

            if (NameMatcher.IsPublisherName(app, itemName))
                records.Add(Scores.IsPublisherName);

            if (parentPath is null)
                return records;

            if (level > 0 && IsPublisherFolder(app, parentPath))
                records.Add(Scores.PublisherFolder);

            if (SystemFolders.IsKnown(parentPath))
                records.Add(Scores.InKnownFolder);

            return records;
        }

        /// <summary>
        /// The same, also for an item named like the folder the app was installed to.
        /// </summary>
        public static IReadOnlyList<ScoreRecord> Score(LeftoverApp app, string? installFolderName, string itemName, string parentPath, int level)
        {
            var records = Score(app, itemName, parentPath, level);

            if (records.Contains(Scores.ExactName) || !NameKey.AreEqual(installFolderName, itemName))
                return records;

            var named = new List<ScoreRecord> { Scores.InstallFolderName, new(2 - level * 2) };

            if (level > 0 && IsPublisherFolder(app, parentPath))
                named.Add(Scores.PublisherFolder);

            if (SystemFolders.IsKnown(parentPath))
                named.Add(Scores.InKnownFolder);

            return named;
        }

        /// <summary>
        /// Lowers the score of items next to each other that rather belong to an app with a similar name: "Studio Two" when
        /// "Studio" was removed.
        /// </summary>
        /// <param name="items">The items with the names they were found by.</param>
        public static void LowerSimilarNames(LeftoverApp app, IReadOnlyList<LeftoverApp> installed, IReadOnlyList<KeyValuePair<Leftover, string>> items)
        {
            if (items.Count == 0)
                return;

            var others = installed.Where(other => !ReferenceEquals(other, app)).ToList();

            foreach (var (item, name) in items)
            {
                if (!NameMatcher.IsNameOf(app, name) && others.Any(other => NameMatcher.IsNameOf(other, name)))
                    item.Score.Add(Scores.NameStillUsed);
            }

            // Names that contain this app's name say nothing against its own folders
            var unrelated = others.Where(other => !other.ProductName.Contains(app.ProductName)).ToList();

            foreach (var (item, name) in items)
            {
                if (unrelated.Any(other => other.ProductName.Contains(name)))
                    item.Score.Add(Scores.SimilarApp);
            }

            var similar = items
                .Where(item => item.Value.Contains(app.ProductName) || app.ProductName.Contains(item.Value))
                .OrderBy(item => TextDistance.Measure(item.Value, app.ProductName, WideOffset))
                .ToList();

            foreach (var (item, name) in similar)
            {
                if (name != similar[0].Value)
                    item.Score.Add(Scores.SimilarApp);
            }
        }

        /// <summary>
        /// Names too short for a comparison have to be the same: "R.E.P.O." and "Repo".
        /// </summary>
        private static IReadOnlyList<ScoreRecord> ScoreShortName(LeftoverApp app, string itemName, string? parentPath, int level)
        {
            if (!NameMatcher.IsSameName(app, itemName))
                return [];

            var depth = new ScoreRecord(2 - level * 2);

            if (parentPath is not null && level > 0 && IsPublisherFolder(app, parentPath))
                return [Scores.ExactName, depth, Scores.PublisherFolder];

            return [Scores.ExactName, depth, Scores.ShortName];
        }

        private static bool IsPublisherFolder(LeftoverApp app, string parentPath)
        {
            var parent = PathText.GetName(parentPath).Replace('_', ' ');

            return parent.Length > 0 && app.Publisher.Contains(parent, StringComparison.OrdinalIgnoreCase) || NameKey.AreEqual(app.Publisher, parent) || NameKey.AreEqual(app.Signer, parent);
        }
    }
}
