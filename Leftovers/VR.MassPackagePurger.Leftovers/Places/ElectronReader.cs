using System.Buffers.Binary;
using System.Text.Json;

namespace VR.MassPackagePurger.Leftovers.Places
{
    /// <summary>
    /// Electron apps keep their data in a folder named in their package.json, and their updates in one named in app-update.yml.
    /// </summary>
    internal static class ElectronReader
    {
        private const string UpdateFolderKey = "updaterCacheDirName:";
        private const string PackageFile = "package.json";
        private const int PrefixLength = 16;
        private const int MaxHeaderLength = 64 * 1024 * 1024;
        private const int MaxPackageLength = 4 * 1024 * 1024;

        public static IEnumerable<AppPlace> Read(string folder, DataRoots roots)
        {
            // Squirrel, the installer of many of these apps, puts every version in a folder of its own
            foreach (var version in Directory.EnumerateDirectories(folder, "app-*").Prepend(folder))
            {
                var resources = Path.Combine(version, "resources");

                if (!Directory.Exists(resources))
                    continue;

                if (ReadName(resources) is { } name && PlaceName.IsUsable(name))
                    yield return new(Path.Combine(roots.Roaming, name), PlaceSource.App);

                if (ReadUpdateFolder(Path.Combine(resources, "app-update.yml")) is { } update && PlaceName.IsUsable(update))
                    yield return new(Path.Combine(roots.Local, update), PlaceSource.App);
            }
        }

        private static string? ReadUpdateFolder(string file)
        {
            if (!File.Exists(file))
                return null;

            return File.ReadLines(file)
                .Where(line => line.StartsWith(UpdateFolderKey, StringComparison.Ordinal))
                .Select(line => line[UpdateFolderKey.Length..].Trim(' ', '\'', '"'))
                .FirstOrDefault();
        }

        private static string? ReadName(string resources)
        {
            var package = Path.Combine(resources, "app", PackageFile);
            var archive = Path.Combine(resources, "app.asar");

            if (File.Exists(package))
                return GetName(File.ReadAllBytes(package));

            if (File.Exists(archive) && ReadPackage(archive) is { } content)
                return GetName(content);

            return null;
        }

        private static string? GetName(byte[] package)
        {
            using var document = JsonDocument.Parse(package, new() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });

            foreach (var key in new[] { "productName", "name" })
            {
                if (document.RootElement.TryGetProperty(key, out var name) && name.ValueKind == JsonValueKind.String && !string.IsNullOrEmpty(name.GetString()))
                    return name.GetString();
            }

            return null;
        }

        /// <summary>
        /// The archive starts with four sizes, then a JSON list of its files, then the files one after another.
        /// </summary>
        private static byte[]? ReadPackage(string archive)
        {
            using var stream = File.OpenRead(archive);
            var prefix = new byte[PrefixLength];
            stream.ReadExactly(prefix);
            var headerSize = BinaryPrimitives.ReadInt32LittleEndian(prefix.AsSpan(4));
            var jsonLength = BinaryPrimitives.ReadInt32LittleEndian(prefix.AsSpan(12));

            if (jsonLength is <= 0 or > MaxHeaderLength || headerSize < jsonLength)
                return null;

            var json = new byte[jsonLength];
            stream.ReadExactly(json);

            using var document = JsonDocument.Parse(json);

            if (!document.RootElement.TryGetProperty("files", out var files) || !files.TryGetProperty(PackageFile, out var entry)
                || !entry.TryGetProperty("offset", out var offset) || !long.TryParse(offset.GetString(), out var start)
                || !entry.TryGetProperty("size", out var size) || !size.TryGetInt32(out var length) || length is <= 0 or > MaxPackageLength)
                return null;

            var package = new byte[length];
            stream.Position = 8L + headerSize + start;
            stream.ReadExactly(package);

            return package;
        }
    }
}
