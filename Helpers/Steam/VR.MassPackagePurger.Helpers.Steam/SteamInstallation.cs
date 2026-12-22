/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): from BCU's SteamHelper SteamInstallation; no
    singleton, built from a folder (tests use a fake one); the registry lookup moved to ISteamEnvironment.
*/

namespace VR.MassPackagePurger.Helpers.Steam
{
    /// <summary>
    /// A Steam installation: its folder, Steam.exe and the steamapps folders of all its libraries.
    /// </summary>
    public sealed class SteamInstallation
    {
        private static readonly string[] LibraryFolderFiles = [@"config\libraryfolders.vdf", @"SteamApps\libraryfolders.vdf"];

        /// <summary>
        /// The installation in <paramref name="installationDirectory"/>.
        /// </summary>
        public SteamInstallation(string installationDirectory)
        {
            this.InstallationDirectory = installationDirectory;
            this.MainExecutableFilename = Path.Combine(installationDirectory, "Steam.exe");
            this.SteamAppsLocations = FindSteamAppsLocations(installationDirectory);
        }

        /// <summary>
        /// Steam's folder.
        /// </summary>
        public string InstallationDirectory { get; }

        /// <summary>
        /// Steam.exe in it.
        /// </summary>
        public string MainExecutableFilename { get; }

        /// <summary>
        /// The existing steamapps folders: Steam's own and those of the libraries in libraryfolders.vdf.
        /// </summary>
        public IReadOnlyList<string> SteamAppsLocations { get; }

        /// <summary>
        /// The installation the environment reports.
        /// </summary>
        /// <exception cref="IOException">Steam was not found.</exception>
        public static SteamInstallation Find(ISteamEnvironment environment)
        {
            ArgumentNullException.ThrowIfNull(environment);

            var directory = environment.FindInstallationDirectory();

            if (directory is null)
                throw new IOException("Failed to detect your Steam installation. Launch Steam, exit it gracefully, and try again.");

            return new SteamInstallation(directory);
        }

        private static List<string> FindSteamAppsLocations(string installationDirectory)
        {
            var locations = new List<string> { Path.Combine(installationDirectory, "SteamApps") };

            // libraryfolders.vdf shows up in more than one place: gather the paths from all of them.
            foreach (var vdfPath in LibraryFolderFiles.Select(file => Path.Combine(installationDirectory, file)))
            {
                if (!File.Exists(vdfPath))
                    continue;

                foreach (var line in File.ReadAllLines(vdfPath))
                {
                    // Key / value pairs in Valve's own format: only "path" (a library's absolute folder) matters.
                    var pieces = line.Split('"').Where(piece => !string.IsNullOrWhiteSpace(piece.Trim())).ToList();

                    if (pieces.Count == 2 && pieces[0] == "path")
                        locations.Add(Path.Combine(pieces[1].Replace(@"\\", @"\", StringComparison.Ordinal), "steamapps"));
                }
            }

            return [.. locations.Distinct(StringComparer.CurrentCultureIgnoreCase).Where(Directory.Exists)];
        }
    }
}