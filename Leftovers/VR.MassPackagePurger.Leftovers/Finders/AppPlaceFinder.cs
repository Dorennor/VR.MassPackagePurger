using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Common.RegistryKeys;
using VR.MassPackagePurger.Leftovers.Places;
using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.Leftovers.Search;

namespace VR.MassPackagePurger.Leftovers.Finders
{
    /// <summary>
    /// Folders, files and keys the app or its installer named before the uninstall and that are still there.
    /// </summary>
    internal sealed class AppPlaceFinder : ILeftoverFinder
    {
        public LeftoverCategory Category => LeftoverCategory.Files;

        public Func<LeftoverApp, IEnumerable<Leftover>> Prepare(SearchContext context)
        {
            return app => app.Places.Select(place => this.Create(context, app, place)).OfType<Leftover>();
        }

        private Leftover? Create(SearchContext context, LeftoverApp app, AppPlace place)
        {
            if (this.CreateItem(app, place) is not { } leftover)
                return null;

            switch (place.Source)
            {
                case PlaceSource.App:
                    leftover.Score.Add(Scores.NamedByApp);

                    break;

                case PlaceSource.Installer:
                    leftover.Score.Add(Scores.RecordedByInstaller);

                    break;

                case PlaceSource.SaveList:
                    leftover.Score.Add(Scores.NamedBySaveList);

                    break;

                default:
                    leftover.Score.Add(Scores.NamedByPrograms);

                    break;
            }

            if (context.FindOtherWithPlace(app, place.Path) is { } other)
                leftover.Score.Add(Scores.SharedWithOther with { Detail = other.Name });

            if (leftover is FileSystemLeftover)
            {
                var path = FolderPath.Normalize(place.Path);

                if (context.IsFolderUsed(path, app) || context.IsPathOfOther(path, app))
                    leftover.Score.Add(Scores.FolderStillUsed);
            }

            context.Owners.RateOwner(app, leftover, [.. place.Path.Split('\\', StringSplitOptions.RemoveEmptyEntries).TakeLast(2)]);

            return leftover;
        }

        private Leftover? CreateItem(LeftoverApp app, AppPlace place)
        {
            if (place.IsKey)
            {
                if (RegistryPath.Exists(place.Path))
                    return new RegistryKeyLeftover(place.Path, app, LeftoverCategory.Registry);

                return null;
            }

            if (Directory.Exists(place.Path))
                return new FileSystemLeftover(new DirectoryInfo(place.Path), app, this.Category);

            if (File.Exists(place.Path))
                return new FileSystemLeftover(new FileInfo(place.Path), app, this.Category);

            return null;
        }
    }
}
