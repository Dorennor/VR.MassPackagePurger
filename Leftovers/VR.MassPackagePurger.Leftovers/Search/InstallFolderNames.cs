using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Leftovers.Search
{
    /// <summary>
    /// What an app calls its own folder: "VLC" for "VLC media player". Its data often goes by the same name.
    /// </summary>
    internal sealed class InstallFolderNames
    {
        private readonly HashSet<string> sharedFolders;

        /// <param name="installed">Folders that hold several of them are places for apps, not apps.</param>
        public InstallFolderNames(IReadOnlyList<LeftoverApp> installed, SearchFolders folders)
        {
            this.sharedFolders = installed.Select(app => FolderPath.Normalize(app.InstallLocation))
                .OfType<string>()
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .GroupBy(Path.GetDirectoryName, StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Key is not null && group.Count() > 1)
                .Select(group => group.Key!)
                .Concat(folders.ProgramFiles)
                .Concat(folders.UserPrograms)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// The first folder below such a place, or the next one when that is the publisher's; null when it can't be told.
        /// </summary>
        public string? Find(LeftoverApp app)
        {
            const int minimumLength = 3;

            var name = (string?)null;

            // Uninstallers may also be in a place of their own: only next to a program of the folder's name, "LGHUB\lghub.exe"
            if (app.InstallLocation is null)
            {
                var folderName = Path.GetFileName(FolderPath.Normalize(app.UninstallerLocation));

                if (app.ProgramNames.Contains(NameKey.Create(folderName)))
                    return folderName;

                return null;
            }

            for (var folder = FolderPath.Normalize(app.InstallLocation); folder is not null; folder = Path.GetDirectoryName(folder))
            {
                if (this.sharedFolders.Contains(folder) || SystemFolders.IsKnown(folder))
                    break;

                // A drive was reached: the names on the way may be anything
                if (Path.GetDirectoryName(folder) is null)
                    return null;

                if (!NameKey.AreEqual(Path.GetFileName(folder), app.Publisher))
                    name = Path.GetFileName(folder);
            }

            if (NameKey.Create(name).Length < minimumLength || !name!.Any(char.IsLetter))
                return null;

            return name;
        }
    }
}