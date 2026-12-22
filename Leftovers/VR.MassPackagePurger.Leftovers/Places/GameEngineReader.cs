namespace VR.MassPackagePurger.Leftovers.Places
{
    /// <summary>
    /// Games made with Unity and Unreal Engine: both name their data folder in their own files.
    /// </summary>
    internal static class GameEngineReader
    {
        public static IEnumerable<AppPlace> Read(string folder, DataRoots roots)
        {
            return ReadUnity(folder, roots).Concat(ReadUnreal(folder, roots));
        }

        /// <summary>
        /// "Game_Data\app.info" holds the company and the product, one per line.
        /// </summary>
        private static IEnumerable<AppPlace> ReadUnity(string folder, DataRoots roots)
        {
            foreach (var data in Directory.EnumerateDirectories(folder, "*_Data"))
            {
                var file = Path.Combine(data, "app.info");

                if (!File.Exists(file))
                    continue;

                var lines = File.ReadLines(file).Take(2).Select(line => line.Trim()).ToList();

                if (lines.Count < 2 || !PlaceName.IsUsable(lines[0]) || !PlaceName.IsUsable(lines[1]))
                    continue;

                yield return new(Path.Combine(roots.LocalLow, lines[0], lines[1]), PlaceSource.App, true);
                yield return new($@"HKEY_CURRENT_USER\SOFTWARE\{lines[0]}\{lines[1]}", PlaceSource.App, true);
            }
        }

        /// <summary>
        /// "Engine" next to "Project\Binaries" and "Project\Content".
        /// </summary>
        private static IEnumerable<AppPlace> ReadUnreal(string folder, DataRoots roots)
        {
            if (!Directory.Exists(Path.Combine(folder, "Engine")))
                yield break;

            foreach (var project in Directory.EnumerateDirectories(folder))
            {
                if (!Directory.Exists(Path.Combine(project, "Binaries")) || !Directory.Exists(Path.Combine(project, "Content")))
                    continue;

                var data = Path.Combine(roots.Local, Path.GetFileName(project));

                // Unreal always makes this one; without it the folder is something else of the same name
                if (Directory.Exists(Path.Combine(data, "Saved")))
                    yield return new(data, PlaceSource.App, true);
            }
        }
    }
}
