using System.Text.RegularExpressions;

using Microsoft.Win32;

namespace VR.MassPackagePurger.Leftovers.Orphans
{
    /// <summary>
    /// Reads Steam's library list (libraryfolders.vdf) and app manifests (appmanifest_*.acf).
    /// </summary>
    public static partial class SteamLibraryReader
    {
        /// <summary>
        /// Library folders (each has a steamapps folder); empty when Steam is not installed.
        /// </summary>
        public static IReadOnlyList<string> GetLibraries()
        {
            if (GetSteamPath() is not { } steam)
                return [];

            var libraries = new List<string> { steam };
            var file = Path.Combine(steam, "steamapps", "libraryfolders.vdf");

            if (File.Exists(file))
                libraries.AddRange(ParseLibraryFolders(File.ReadAllText(file)));

            return [.. libraries
                .Select(path => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path)))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Where(path => Directory.Exists(Path.Combine(path, "steamapps")))];
        }

        public static IEnumerable<string> ParseLibraryFolders(string vdf)
        {
            foreach (Match match in PathValue().Matches(vdf))
                yield return Unescape(match.Groups[1].Value);
        }

        /// <summary>
        /// App id and install folder name of one appmanifest_*.acf.
        /// </summary>
        public static (string AppId, string InstallDir) ParseManifest(string acf)
        {
            var appId = AppIdValue().Match(acf);
            var installDir = InstallDirValue().Match(acf);
            var id = string.Empty;
            var dir = string.Empty;

            if (appId.Success)
                id = appId.Groups[1].Value;

            if (installDir.Success)
                dir = Unescape(installDir.Groups[1].Value);

            return (id, dir);
        }

        private static string Unescape(string value)
        {
            return value.Replace(@"\\", @"\", StringComparison.Ordinal);
        }

        private static string? GetSteamPath()
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");

            if (key?.GetValue("SteamPath") is string path && Directory.Exists(path))
                return path;

            return null;
        }

        [GeneratedRegex("\"path\"\\s+\"([^\"]+)\"", RegexOptions.IgnoreCase)]
        private static partial Regex PathValue();

        [GeneratedRegex("\"appid\"\\s+\"(\\d+)\"", RegexOptions.IgnoreCase)]
        private static partial Regex AppIdValue();

        [GeneratedRegex("\"installdir\"\\s+\"([^\"]+)\"", RegexOptions.IgnoreCase)]
        private static partial Regex InstallDirValue();
    }
}