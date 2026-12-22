/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): the reading part of BCU's SteamHelper
    SteamApplicationInfo and the list commands of its Program, for a given installation.
*/

using System.Globalization;
using System.Text.RegularExpressions;

namespace VR.MassPackagePurger.Helpers.Steam
{
    /// <summary>
    /// Reads the installed apps of a Steam installation from its app manifests.
    /// </summary>
    public static partial class SteamApps
    {
        private const string ManifestPattern = "appmanifest_*.acf";

        private const int ManifestPrefixLength = 12;

        /// <summary>
        /// The ids of all installed apps, sorted, each once.
        /// </summary>
        public static IEnumerable<int> ListAppIds(SteamInstallation installation)
        {
            ArgumentNullException.ThrowIfNull(installation);

            var ids = new SortedSet<int>();

            foreach (var location in installation.SteamAppsLocations)
            {
                foreach (var manifest in Directory.GetFiles(location, ManifestPattern))
                {
                    if (int.TryParse(Path.GetFileNameWithoutExtension(manifest)[ManifestPrefixLength..], out var id))
                        ids.Add(id);
                }
            }

            return ids;
        }

        /// <summary>
        /// All installed apps with their info, sorted by id.
        /// </summary>
        public static IEnumerable<SteamAppInfo> ListApps(SteamInstallation installation)
        {
            ArgumentNullException.ThrowIfNull(installation);

            var query = from location in installation.SteamAppsLocations
                        let appsDirectory = new DirectoryInfo(location)
                        from manifest in appsDirectory.GetFiles(ManifestPattern)
                        let info = FromAppManifest(installation, manifest, appsDirectory)
                        where info is not null
                        orderby info.AppId
                        select info;

            return [.. query];
        }

        /// <summary>
        /// The app a manifest file describes, or null when the file name is not appmanifest_&lt;id&gt;.acf.
        /// </summary>
        public static SteamAppInfo? FromAppManifest(SteamInstallation installation, FileInfo manifestFile, DirectoryInfo appsDirectory)
        {
            ArgumentNullException.ThrowIfNull(manifestFile);

            var match = ManifestNameRegex().Match(manifestFile.Name);

            if (!match.Success || match.Groups[1].Value.Length == 0)
                return null;

            return Read(installation, int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture), manifestFile, appsDirectory);
        }

        /// <summary>
        /// The installed app <paramref name="appId"/>.
        /// </summary>
        /// <exception cref="ArgumentException">No library has it.</exception>
        public static SteamAppInfo FromAppId(SteamInstallation installation, int appId)
        {
            ArgumentNullException.ThrowIfNull(installation);

            var idText = appId.ToString("G", CultureInfo.InvariantCulture);

            foreach (var location in installation.SteamAppsLocations)
            {
                var manifest = Directory.GetFiles(location, ManifestPattern)
                    .FirstOrDefault(path => idText.Equals(Path.GetFileNameWithoutExtension(path)[ManifestPrefixLength..], StringComparison.InvariantCulture));

                if (!string.IsNullOrEmpty(manifest))
                    return Read(installation, appId, new FileInfo(manifest), new DirectoryInfo(location));
            }

            throw new ArgumentException("Could not find Steam App with the ID " + idText);
        }

        /// <summary>
        /// The value of <paramref name="keyName"/> in the manifest lines: the last quoted part of the first line that has
        /// the quoted key, or null.
        /// </summary>
        public static string? GetManifestValue(string[] manifestLines, string keyName)
        {
            ArgumentNullException.ThrowIfNull(manifestLines);
            ArgumentNullException.ThrowIfNull(keyName);

            var quotedKey = $"\"{keyName.Trim().Trim('"')}\"";
            var line = manifestLines.FirstOrDefault(text => text.Contains(quotedKey, StringComparison.InvariantCultureIgnoreCase));

            if (string.IsNullOrEmpty(line))
                return null;

            return line.Split('"').Select(part => part.Trim()).LastOrDefault(part => part.Length > 0);
        }

        private static SteamAppInfo Read(SteamInstallation installation, int appId, FileInfo manifestFile, DirectoryInfo appsDirectory)
        {
            var idText = appId.ToString("G", CultureInfo.InvariantCulture);
            var manifestLines = File.ReadAllLines(manifestFile.FullName);
            var name = GetManifestValue(manifestLines, "name");
            var installDirName = GetManifestValue(manifestLines, "installdir");
            string? installDirectory = null;

            if (!string.IsNullOrEmpty(installDirName))
            {
                var path = Path.Combine(appsDirectory.FullName, "common", installDirName);

                if (Directory.Exists(path))
                    installDirectory = path;

                name ??= installDirName;
            }

            var workshopDirectory = appsDirectory.GetDirectories("workshop").SingleOrDefault();

            return new SteamAppInfo(appId)
            {
                Name = name,
                SizeOnDisk = GetManifestValue(manifestLines, "SizeOnDisk"),

                // "C:\Steam\steam.exe" steam://uninstall/123
                UninstallString = $"\"{installation.MainExecutableFilename}\" steam://uninstall/{idText}",
                ManifestPath = manifestFile.FullName,
                InstallDirectory = installDirectory,
                DownloadDirectory = appsDirectory.GetDirectories("downloading").SingleOrDefault()?.GetDirectories(idText).SingleOrDefault()?.FullName,
                WorkshopManifestPath = workshopDirectory?.GetFiles($"appworkshop_{idText}.acf").SingleOrDefault()?.FullName,
                WorkshopDirectory = workshopDirectory?.GetDirectories("content").SingleOrDefault()?.GetDirectories(idText).SingleOrDefault()?.FullName,
            };
        }

        [GeneratedRegex(@"appmanifest_(\d+)\.acf")]
        private static partial Regex ManifestNameRegex();
    }
}