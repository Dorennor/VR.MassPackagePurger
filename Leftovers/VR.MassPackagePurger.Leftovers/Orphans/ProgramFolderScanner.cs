/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Leftovers.Finders;
using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.Leftovers.Search;

namespace VR.MassPackagePurger.Leftovers.Orphans
{
    /// <summary>
    /// Folders in Program Files, two levels deep, that no installed app uses.
    /// </summary>
    internal sealed class ProgramFolderScanner
    {
        private const int DeepestLevel = 1;
        private const int ManyFiles = 100;
        private const int FileCountLimit = 2000;
        private const int MinimumNameLength = 4;

        private readonly SearchContext context;
        private readonly IReadOnlyList<string> locations;
        private readonly IReadOnlyList<string> names;
        private readonly IReadOnlyList<string> publishers;
        private readonly CancellationToken cancellationToken;

        public ProgramFolderScanner(SearchContext context, CancellationToken cancellationToken)
        {
            this.context = context;
            this.cancellationToken = cancellationToken;
            this.locations = [.. context.Installed
                .SelectMany(app => new[] { app.InstallLocation, app.UninstallerLocation })
                .Select(FolderPath.Normalize)
                .OfType<string>()
                .Except(context.Folders.ProgramFiles, StringComparer.OrdinalIgnoreCase)
                .Distinct(StringComparer.OrdinalIgnoreCase)];
            this.names = Distinct(context.Installed.Select(app => app.ProductName));
            this.publishers = Distinct(context.Installed.Select(app => app.Publisher));
        }

        public IEnumerable<Leftover> Find()
        {
            return this.context.Folders.ProgramFiles
                .Concat(this.context.Folders.UserPrograms)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .SelectMany(root => this.Find(new FolderNode(new(root)), 0));
        }

        private static IReadOnlyList<string> Distinct(IEnumerable<string> names)
        {
            return [.. names.Where(name => name.Length >= MinimumNameLength).Distinct(StringComparer.OrdinalIgnoreCase)];
        }

        private static bool ContainsAny(string name, IReadOnlyList<string> parts)
        {
            return parts.Any(part => name.Contains(part, StringComparison.OrdinalIgnoreCase));
        }

        private IEnumerable<Leftover> Find(FolderNode parent, int level)
        {
            foreach (var node in parent.Children)
            {
                this.cancellationToken.ThrowIfCancellationRequested();

                var folder = node.Folder;

                if (node.IsKnown || this.locations.Any(location => FolderPath.IsInside(location, folder.FullName)))
                    continue;

                var content = FolderContent.Read(folder, FileCountLimit);
                var isGeneric = ContainsAny(folder.Name, FolderFinder.GenericNames);
                var nameIsUsed = ContainsAny(folder.Name, this.names);

                // A folder that only groups others: look at those too
                if (level < DeepestLevel && content is { FileCount: > 0, HasFilesDirectly: false } && !isGeneric && !nameIsUsed)
                {
                    foreach (var inside in this.Find(node, level + 1))
                        yield return inside;
                }

                var leftover = new FileSystemLeftover(folder, null, LeftoverCategory.ProgramFiles);
                var score = leftover.Score;

                if (content.FileCount == 0)
                    score.Add(Scores.EmptyFolder);
                else if (content.HasExecutables)
                    score.Add(Scores.ExecutablesPresent);
                else
                    score.Add(Scores.FilesPresent);

                if (this.locations.Any(location => FolderPath.IsInside(folder.FullName, location)))
                    score.Add(Scores.FolderStillUsed);

                if (ContainsAny(folder.Name, this.publishers))
                    score.Add(Scores.PublisherStillUsed);

                if (nameIsUsed)
                    score.Add(Scores.NameStillUsed);

                if (isGeneric)
                    score.Add(Scores.GenericName);

                if (content.FileCount > ManyFiles)
                    score.Add(Scores.ManyFiles);

                if (level > 0)
                    score.Add(new ScoreRecord(level * -2));

                if (!content.HasSubdirectories)
                    score.Add(Scores.NoSubfolders);

                yield return leftover;
            }
        }
    }
}
