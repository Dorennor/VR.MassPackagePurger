using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.Leftovers.Search;
using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Leftovers.Orphans
{
    /// <summary>
    /// Orphaned folders outside Program Files: data folders (ProgramData, AppData) and game saves whose name matches no
    /// installed app, and Steam library folders no manifest refers to. Data folders are only preselected when empty;
    /// saves never are. Program Files itself is searched by <see cref="ProgramFolderScanner"/>.
    /// </summary>
    internal sealed class OrphanFolderScanner
    {
        private const int ManyFiles = 100;
        private const int FileCountLimit = 2000;
        private static readonly TimeSpan RecentlyChanged = TimeSpan.FromDays(30);

        /// <summary>
        /// Windows and driver folders in ProgramData / AppData that belong to no app in the list.
        /// </summary>
        private static readonly HashSet<string> SkippedNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "Microsoft", "Packages", "Package Cache", "Temp", "Programs", "VirtualStore", "D3DSCache", "CrashDumps",
            "ConnectedDevicesPlatform", "Comms", "PeerDistRepub", "Publishers", "SoftwareDistribution", "ssh", "USOPrivate",
            "USOShared", "WindowsHolographicDevices", "regid.1991-06.com.microsoft", "PlaceholderTileLogoFolder", "IconCache",
            "History", "Application Data", "Desktop", "Documents", "Start Menu", "Templates", "Favorites", "Microsoft_Corporation",
            "MicrosoftEdge", "Windows", "Windows Defender", "Windows Security Health", "Intel", "AMD", "NVIDIA", "NVIDIA Corporation",
            "Realtek", "Dolby", "DTS", "Waves", "Logs", "Diagnosis", "Device Stage", "dbg", "Sandbox", "Python", "pip", "npm",
            "npm-cache", "nvm", "NuGet", "Steam",
        };

        private readonly CancellationToken cancellationToken;
        private readonly SearchContext context;
        private AppNameIndex names = new([]);
        private List<string> installLocations = [];

        public OrphanFolderScanner(SearchContext context, CancellationToken cancellationToken)
        {
            this.context = context;
            this.cancellationToken = cancellationToken;
        }

        public IReadOnlyList<Leftover> Find(OrphanLocations locations)
        {
            var installed = this.context.Installed;
            this.names = new(installed.SelectMany(app => new[] { app.ProductName, app.Publisher, app.Name }));
            this.installLocations = [.. installed
                .SelectMany(app => new[] { app.InstallLocation, app.UninstallerLocation })
                .Select(FolderPath.Normalize)
                .OfType<string>()
                .Distinct(StringComparer.OrdinalIgnoreCase)];

            var results = new List<Leftover>();
            var roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

            this.ScanData(results, locations, OrphanLocations.ProgramData, LeftoverCategory.ProgramData, Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData));
            this.ScanData(results, locations, OrphanLocations.AppDataRoaming, LeftoverCategory.AppDataRoaming, roaming);
            this.ScanData(results, locations, OrphanLocations.AppDataLocal, LeftoverCategory.AppDataLocal, local);
            this.ScanData(results, locations, OrphanLocations.AppDataLocalLow, LeftoverCategory.AppDataLocalLow, Path.Combine(profile, "AppData", "LocalLow"));

            if (locations.HasFlag(OrphanLocations.GameSaves))
            {
                this.ScanFolder(results, LeftoverCategory.GameSaves, Path.Combine(profile, "Saved Games"), true);
                this.ScanFolder(results, LeftoverCategory.GameSaves, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "My Games"), true);
            }

            if (locations.HasFlag(OrphanLocations.SteamLibraries))
                this.ScanSteam(results);

            return results;
        }

        private void ScanData(List<Leftover> results, OrphanLocations wanted, OrphanLocations location, LeftoverCategory category, string root)
        {
            if (wanted.HasFlag(location))
                this.ScanFolder(results, category, root, false);
        }

        internal void ScanFolder(List<Leftover> results, LeftoverCategory category, string root, bool saves)
        {
            if (!Directory.Exists(root))
                return;

            foreach (var folder in SafeDirectories(new DirectoryInfo(root)))
            {
                this.cancellationToken.ThrowIfCancellationRequested();

                if (this.IsSkipped(folder))
                    continue;

                var content = FolderContent.Read(folder, FileCountLimit);
                var leftover = new FileSystemLeftover(folder, null, category);

                if (content.FileCount == 0)
                {
                    leftover.Score.Add(Scores.EmptyFolder);

                    if (!content.HasSubdirectories)
                        leftover.Score.Add(Scores.NoSubfolders);

                    results.Add(leftover);

                    continue;
                }

                leftover.Score.Add(new ScoreRecord(1, ScoreReason.NoInstalledApp));

                if (content.HasExecutables)
                    leftover.Score.Add(Scores.ExecutablesPresent);
                else
                    leftover.Score.Add(Scores.FilesPresent);

                if (content.FileCount > ManyFiles)
                    leftover.Score.Add(Scores.ManyFiles);

                if (DateTime.Now - content.LastWrite < RecentlyChanged)
                    leftover.Score.Add(new ScoreRecord(-3, ScoreReason.ChangedRecently));

                if (this.FindOwner(folder) is { } owner)
                    leftover.Score.Add(Scores.BelongsToOther with { Detail = owner.Name });

                leftover.HoldsGameSaves = saves;

                // Saves are precious and their folder names rarely match the game: at most "unsure", never checked.
                var total = leftover.Score.Total;

                if (saves && total > 1)
                    leftover.Score.Add(new ScoreRecord(1 - total, ScoreReason.GameSaves));

                results.Add(leftover);
            }
        }

        /// <summary>
        /// An installed app that says it keeps its data in the folder, that has a program of its name, or that a folder inside is named after: "GOG Sp. z o.o\GOG GALAXY".
        /// </summary>
        private LeftoverApp? FindOwner(DirectoryInfo folder)
        {
            if (this.context.FindWithPlace(folder.FullName) is { } app)
                return app;

            if (this.context.Owners.FindByProgram(folder.Name, null) is { } sameName)
                return sameName;

            return SafeDirectories(folder).Select(child => this.context.Owners.FindOwner([folder.Name, child.Name])).FirstOrDefault(owner => owner is not null);
        }

        private bool IsSkipped(DirectoryInfo folder)
        {
            if (SkippedNames.Contains(folder.Name) || folder.Name.StartsWith("Microsoft.", StringComparison.OrdinalIgnoreCase))
                return true;

            if ((folder.Attributes & (FileAttributes.System | FileAttributes.ReparsePoint)) != 0)
                return true;

            if (SystemFolders.IsSystem(folder) || SystemFolders.IsKnown(folder.FullName))
                return true;

            if (this.installLocations.Any(location => FolderPath.IsInside(folder.FullName, location) || FolderPath.IsInside(location, folder.FullName)))
                return true;

            return this.names.IsUsed(folder.Name);
        }

        /// <summary>
        /// steamapps\common folders, and workshop content / shader caches by app id, that no appmanifest refers to.
        /// </summary>
        private void ScanSteam(List<Leftover> results)
        {
            foreach (var library in SteamLibraryReader.GetLibraries())
            {
                var steamApps = Path.Combine(library, "steamapps");
                var manifests = SafeFiles(steamApps, "appmanifest_*.acf")
                    .Select(file => SteamLibraryReader.ParseManifest(ReadText(file)))
                    .ToList();

                var installDirs = manifests.Select(manifest => manifest.InstallDir).ToHashSet(StringComparer.OrdinalIgnoreCase);
                var appIds = manifests.Select(manifest => manifest.AppId).ToHashSet(StringComparer.Ordinal);

                // A library with no manifests at all is more likely unreadable than empty: leave it alone.
                if (manifests.Count == 0)
                    continue;

                this.AddSteamOrphans(results, Path.Combine(steamApps, "common"), folder => installDirs.Contains(folder.Name));
                this.AddSteamOrphans(results, Path.Combine(steamApps, "workshop", "content"), folder => appIds.Contains(folder.Name));
                this.AddSteamOrphans(results, Path.Combine(steamApps, "shadercache"), folder => appIds.Contains(folder.Name));
            }
        }

        private void AddSteamOrphans(List<Leftover> results, string root, Func<DirectoryInfo, bool> isKnown)
        {
            if (!Directory.Exists(root))
                return;

            foreach (var folder in SafeDirectories(new DirectoryInfo(root)))
            {
                this.cancellationToken.ThrowIfCancellationRequested();

                if (isKnown(folder))
                    continue;

                var content = FolderContent.Read(folder, FileCountLimit);
                var leftover = new FileSystemLeftover(folder, null, LeftoverCategory.SteamLibraries);
                leftover.Score.Add(new ScoreRecord(3, ScoreReason.NoSteamManifest));

                if (content.FileCount == 0)
                    leftover.Score.Add(Scores.EmptyFolder);
                else if (content.HasExecutables)
                    leftover.Score.Add(new ScoreRecord(-2, ScoreReason.ExecutablesPresent));

                results.Add(leftover);
            }
        }

        private static IEnumerable<DirectoryInfo> SafeDirectories(DirectoryInfo root)
        {
            try
            {
                return root.GetDirectories();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                return [];
            }
        }

        private static IEnumerable<string> SafeFiles(string folder, string pattern)
        {
            try
            {
                return Directory.GetFiles(folder, pattern);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                return [];
            }
        }

        private static string ReadText(string file)
        {
            try
            {
                return File.ReadAllText(file);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return string.Empty;
            }
        }
    }
}