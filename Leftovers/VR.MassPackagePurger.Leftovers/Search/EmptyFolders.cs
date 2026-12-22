using System.Security;

using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Leftovers.Search
{
    /// <summary>
    /// Folders around the found ones: "BulwarkStudios" once "BulwarkStudios\Ixion" is gone, and publisher folders that are empty already.
    /// </summary>
    internal static class EmptyFolders
    {
        public static IEnumerable<Leftover> Find(SearchContext context, IReadOnlyList<LeftoverApp> removed, IReadOnlyList<Leftover> found)
        {
            foreach (var app in removed)
            {
                var own = found.OfType<FileSystemLeftover>().Where(leftover => ReferenceEquals(leftover.App, app)).ToList();
                var sure = own.Where(leftover => leftover.Score.Confidence >= LeftoverConfidence.Good)
                    .Select(leftover => PathText.Trim(leftover.Location))
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                var known = own.Select(leftover => PathText.Trim(leftover.Location)).ToHashSet(StringComparer.OrdinalIgnoreCase);

                foreach (var parent in sure.Select(Path.GetDirectoryName).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    if (!known.Contains(parent) && IsInSearchedFolder(context, parent) && HoldsOnly(parent, sure))
                        yield return Create(context, app, parent, Scores.AllSubfoldersMatched);
                }

                foreach (var folder in GetPublisherFolders(context, app))
                {
                    if (!known.Contains(folder) && Directory.Exists(folder) && HoldsOnly(folder, []))
                        yield return Create(context, app, folder, Scores.EmptyFolder);
                }
            }
        }

        private static IEnumerable<string> GetPublisherFolders(SearchContext context, LeftoverApp app)
        {
            if (app.Publisher.Length == 0 || app.Publisher.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                return [];

            return context.Folders.Data.Concat(context.Folders.ProgramFiles).Select(root => Path.Combine(root, app.Publisher));
        }

        private static bool IsInSearchedFolder(SearchContext context, string folder)
        {
            return !SystemFolders.IsKnown(folder) && !SystemFolders.IsSystemPath(folder)
                && context.Folders.Data.Concat(context.Folders.ProgramFiles).Any(root => folder.StartsWith(root + '\\', StringComparison.OrdinalIgnoreCase));
        }

        private static bool HoldsOnly(string folder, HashSet<string> items)
        {
            try
            {
                return Directory.EnumerateFileSystemEntries(folder).All(items.Contains);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
            {
                return false;
            }
        }

        private static FileSystemLeftover Create(SearchContext context, LeftoverApp app, string folder, ScoreRecord reason)
        {
            var leftover = new FileSystemLeftover(new DirectoryInfo(folder), app, LeftoverCategory.Files);
            leftover.Score.Add(reason);

            if (context.IsFolderUsed(FolderPath.Normalize(folder), app))
                leftover.Score.Add(Scores.FolderStillUsed);

            context.Owners.RateOwner(app, leftover, [Path.GetFileName(folder)]);

            return leftover;
        }
    }
}
