namespace VR.MassPackagePurger.Integration.Tests.Helpers.Steam
{
    /// <summary>
    /// A fake Steam installation in a temp folder: Steam's own folder (with steamapps) and extra libraries listed in
    /// libraryfolders.vdf, app manifests, game folders, downloading / workshop data. Deleted on Dispose.
    /// </summary>
    internal sealed class SteamLibraryFixture : IDisposable
    {
        public SteamLibraryFixture()
        {
            this.Root = Path.Combine(Path.GetTempPath(), "MppSteam_" + Guid.NewGuid().ToString("N"));
            this.SteamDirectory = Directory.CreateDirectory(Path.Combine(this.Root, "Steam")).FullName;
            this.MainApps = Directory.CreateDirectory(Path.Combine(this.SteamDirectory, "steamapps")).FullName;
        }

        public string Root { get; }

        public string SteamDirectory { get; }

        /// <summary>
        /// Steam's own steamapps folder.
        /// </summary>
        public string MainApps { get; }

        /// <summary>
        /// Adds a library folder (written to config\libraryfolders.vdf in Steam's current format) and returns its
        /// steamapps folder.
        /// </summary>
        public string AddLibrary(string name)
        {
            var library = Path.Combine(this.Root, name);
            var apps = Directory.CreateDirectory(Path.Combine(library, "steamapps")).FullName;
            var config = Directory.CreateDirectory(Path.Combine(this.SteamDirectory, "config")).FullName;
            var vdf = Path.Combine(config, "libraryfolders.vdf");
            var lines = new List<string>();

            if (File.Exists(vdf))
                lines.AddRange(File.ReadAllLines(vdf).SkipLast(1));
            else
                lines.AddRange(["\"libraryfolders\"", "{", "\t\"0\"", "\t{", $"\t\t\"path\"\t\t\"{Escape(this.SteamDirectory)}\"", "\t}"]);

            lines.AddRange([$"\t\"{lines.Count}\"", "\t{", $"\t\t\"path\"\t\t\"{Escape(library)}\"", "\t\t\"label\"\t\t\"\"", "\t}", "}"]);
            File.WriteAllLines(vdf, lines);

            return apps;
        }

        /// <summary>
        /// Adds an installed app: its manifest and (unless <paramref name="withFolder"/> is false) its game folder with a file.
        /// </summary>
        public string AddApp(string appsFolder, int appId, string? name, string installDir, long size = 1000, bool withFolder = true)
        {
            var lines = new List<string> { "\"AppState\"", "{", $"\t\"appid\"\t\t\"{appId}\"" };

            if (name is not null)
                lines.Add($"\t\"name\"\t\t\"{name}\"");

            lines.Add($"\t\"installdir\"\t\t\"{installDir}\"");
            lines.Add($"\t\"SizeOnDisk\"\t\t\"{size}\"");
            lines.Add("}");
            var manifest = Path.Combine(appsFolder, $"appmanifest_{appId}.acf");
            File.WriteAllLines(manifest, lines);

            if (withFolder)
            {
                var folder = Directory.CreateDirectory(Path.Combine(appsFolder, "common", installDir)).FullName;
                File.WriteAllText(Path.Combine(folder, "game.exe"), "MZ");
            }

            return manifest;
        }

        /// <summary>
        /// Creates a folder (and returns it) under the steamapps folder, e.g. downloading\440.
        /// </summary>
        public static string AddFolder(string appsFolder, params string[] parts)
        {
            var folder = Directory.CreateDirectory(Path.Combine([appsFolder, .. parts])).FullName;
            File.WriteAllText(Path.Combine(folder, "data.bin"), "x");

            return folder;
        }

        public void Dispose()
        {
            Directory.Delete(this.Root, true);
        }

        private static string Escape(string path)
        {
            return path.Replace(@"\", @"\\", StringComparison.Ordinal);
        }
    }
}