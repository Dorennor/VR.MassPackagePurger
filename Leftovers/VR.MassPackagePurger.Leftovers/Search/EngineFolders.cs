namespace VR.MassPackagePurger.Leftovers.Search
{
    /// <summary>
    /// Folders where a game engine keeps the data of all games made with it, each in a folder with the game's name.
    /// </summary>
    internal static class EngineFolders
    {
        private static readonly string[][] Paths = [["Godot", "app_userdata"], ["RenPy"]];

        /// <param name="names">From below the data folder of Windows down to the folder itself.</param>
        public static bool IsOne(IReadOnlyList<string> names)
        {
            return Paths.Any(path => path.SequenceEqual(names, StringComparer.OrdinalIgnoreCase));
        }
    }
}
