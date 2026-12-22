/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Security;

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Common.RegistryKeys;
using VR.MassPackagePurger.Leftovers.Finders;
using VR.MassPackagePurger.Leftovers.Finders.Registry;
using VR.MassPackagePurger.Leftovers.Orphans;
using VR.MassPackagePurger.Leftovers.Search;
using VR.MassPackagePurger.Logging;
using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Leftovers
{
    internal sealed class LeftoverSearch : ILeftoverSearch
    {
        private readonly IReadOnlyList<ILeftoverFinder> finders;
        private readonly ILogger<LeftoverSearch> logger;

        public LeftoverSearch(IEnumerable<ILeftoverFinder> finders, ILogger<LeftoverSearch> logger)
        {
            this.logger = logger;
            this.finders = [.. finders];
        }

        public IReadOnlyList<Leftover> Find(IReadOnlyList<LeftoverApp> removed, IReadOnlyList<LeftoverApp> installed, IReadOnlyList<string> programFiles,
            Action<SearchProgress>? progress, CancellationToken cancellationToken)
        {
            var context = new SearchContext(installed, SearchFolders.OfThisPc(programFiles));
            var found = new List<Leftover>();
            var total = this.finders.Count * removed.Count;

            for (var i = 0; i < this.finders.Count; i++)
            {
                var finder = this.finders[i];
                Func<LeftoverApp, IEnumerable<Leftover>>? find = null;

                for (var j = 0; j < removed.Count; j++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    progress?.Invoke(new(finder.Category, removed[j].Name, i * removed.Count + j, total));

                    try
                    {
                        find ??= finder.Prepare(context);
                        found.AddRange(find(removed[j]));
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or ArgumentException or InvalidOperationException)
                    {
                        // One finder that fails must not end the search
                        this.logger.LogSkippedPart($"{finder.Category}, {removed[j].Name}", ex);
                    }
                }
            }

            var unique = CleanUp(found);
            var items = CleanUp([.. unique, .. EmptyFolders.Find(context, removed, unique), .. EmptyKeys.Find(context, SoftwareKeyFinder.DefaultRoots, removed, unique)]);
            InstallTimes.Rate(context, items);
            MarkSaves(items);

            return items;
        }

        public IReadOnlyList<Leftover> FindOrphans(IReadOnlyList<LeftoverApp> installed, OrphanLocations locations, IReadOnlyList<string> programFiles,
            CancellationToken cancellationToken)
        {
            var found = new List<Leftover>();

            // An app without its key in the list of installed apps is an orphan itself
            if (locations.HasFlag(OrphanLocations.ProgramFiles))
            {
                var registered = installed.Where(app => RegistryPath.Exists(app.RegistryPath)).ToList();
                found.AddRange(new ProgramFolderScanner(new(registered, SearchFolders.OfThisPc(programFiles)), cancellationToken).Find());
            }

            found.AddRange(new OrphanFolderScanner(new(installed, SearchFolders.OfThisPc(programFiles)), cancellationToken).Find(locations));

            return CleanUp(found);
        }

        /// <summary>
        /// Each item once per app, without anything that must never be offered.
        /// </summary>
        internal static IReadOnlyList<Leftover> CleanUp(IEnumerable<Leftover> found)
        {
            var unique = new Dictionary<(LeftoverApp? App, string Location), Leftover>();

            foreach (var leftover in found.Where(leftover => !IsUntouchable(leftover)))
            {
                var key = (leftover.App, PathText.Trim(leftover.Location).ToUpperInvariant());

                if (!unique.TryAdd(key, leftover))
                    unique[key].Score.Add(leftover.Score.Records);
            }

            return [.. unique.Values];
        }

        /// <summary>
        /// Saves are gone with a folder around them as well.
        /// </summary>
        private static void MarkSaves(IReadOnlyList<Leftover> items)
        {
            foreach (var item in items)
            {
                var path = PathText.Trim(item.Location);

                item.HoldsGameSaves |= item.App?.Places.Any(place => place.MayHoldSaves && (IsSameOrInside(path, place.Path) || IsSameOrInside(place.Path, path))) == true;
            }
        }

        private static bool IsSameOrInside(string folder, string path)
        {
            return path.Equals(folder, StringComparison.OrdinalIgnoreCase) || path.StartsWith(folder + '\\', StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsUntouchable(Leftover leftover)
        {
            var ownFolder = FolderPath.Normalize(AppContext.BaseDirectory);

            switch (leftover)
            {
                case FileSystemLeftover file:
                    var path = FolderPath.Normalize(file.Item.FullName);

                    return path is null
                        || FolderPath.IsInside(ownFolder, path)
                        || FolderPath.IsInside(path, ownFolder)
                        || FolderPath.IsInside(WindowsFolders.WindowsDirectory, path) && file.Category is not (LeftoverCategory.Prefetch or LeftoverCategory.UninstallerFolder)
                        || SystemFolders.HoldsKnownFolder(path);

                case StartupLeftover startup:
                    return FolderPath.IsInside(ownFolder, FolderPath.Normalize(startup.Entry.CommandFilePath));

                default:
                    return false;
            }
        }
    }
}