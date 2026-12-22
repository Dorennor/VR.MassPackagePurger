using System.Security;

using VR.MassPackagePurger.Common.RegistryKeys;
using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Leftovers.Saves
{
    /// <summary>
    /// Turns the paths of the save list into those of this PC.
    /// </summary>
    internal sealed class SavePathResolver
    {
        private const string GameFolder = "<base>";
        private const string AnyFolders = "**";
        private const int MaxMatches = 50;

        private readonly IReadOnlyDictionary<string, string> folders;

        public SavePathResolver(IReadOnlyDictionary<string, string> folders)
        {
            this.folders = folders;
        }

        public static IReadOnlyDictionary<string, string> DefaultFolders => new Dictionary<string, string>
        {
            ["<home>"] = WindowsFolders.UserProfile,
            ["<winAppData>"] = WindowsFolders.AppData,
            ["<winLocalAppData>"] = WindowsFolders.LocalAppData,
            ["<winLocalAppDataLow>"] = Path.Combine(WindowsFolders.UserProfile, "AppData", "LocalLow"),
            ["<winDocuments>"] = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            ["<winPublic>"] = Environment.GetEnvironmentVariable("PUBLIC") ?? string.Empty,
            ["<winProgramData>"] = WindowsFolders.CommonAppData,
        };

        /// <summary>
        /// Files, folders and keys that exist; a path that ends in a pattern gives the folder it is about.
        /// </summary>
        public IReadOnlyList<string> Resolve(string pattern, string? installLocation)
        {
            if (pattern.StartsWith("HKEY_", StringComparison.OrdinalIgnoreCase))
                return ResolveKey(pattern.Replace('/', '\\'));

            // Account numbers and names are not known: any will do
            var parts = pattern.Replace("<storeUserId>", "*", StringComparison.Ordinal)
                .Replace("<osUserName>", Environment.UserName, StringComparison.Ordinal)
                .Split('/', StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length < 2 || this.GetRoot(parts[0], installLocation) is not { Length: > 0 } root || parts.Skip(1).Any(part => part.Contains('<') || part == ".."))
                return [];

            var found = new List<string>();

            try
            {
                Expand(root, parts.AsSpan(1), found);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or ArgumentException)
            {
                // What was found before counts
            }

            return found;
        }

        private static IReadOnlyList<string> ResolveKey(string path)
        {
            const int fewestParts = 4;

            // "HKEY_CURRENT_USER\Software\Company\Game": anything shorter is more than a game's
            if (path.Contains('*') || path.Split('\\').Length < fewestParts || !RegistryPath.Exists(path))
                return [];

            return [path];
        }

        private static void Expand(string folder, ReadOnlySpan<string> parts, List<string> found)
        {
            if (found.Count >= MaxMatches)
                return;

            var part = parts[0];
            var isLast = parts.Length == 1;

            if (!part.Contains('*'))
            {
                var path = Path.Combine(folder, part);

                if (isLast && Path.Exists(path) && IsOwn(path))
                    found.Add(path);
                else if (!isLast && Directory.Exists(path))
                    Expand(path, parts[1..], found);

                return;
            }

            // "Game\*.sav" and "Game\**\save": the folder is the game's
            if ((isLast || part == AnyFolders) && IsOwn(folder))
            {
                found.Add(folder);

                return;
            }

            if (part == AnyFolders)
                return;

            if (isLast)
            {
                found.AddRange(Directory.EnumerateFiles(folder, part).Take(MaxMatches));

                return;
            }

            foreach (var match in Directory.EnumerateDirectories(folder, part))
                Expand(match, parts[1..], found);
        }

        private static bool IsOwn(string path)
        {
            return !SystemFolders.HoldsKnownFolder(path) && !SystemFolders.IsSystemPath(path);
        }

        private string? GetRoot(string name, string? installLocation)
        {
            if (name == GameFolder)
                return installLocation;

            return this.folders.GetValueOrDefault(name);
        }
    }
}
