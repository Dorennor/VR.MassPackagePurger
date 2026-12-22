namespace VR.MassPackagePurger.Helpers.FolderRemoval
{
    /// <summary>
    /// Folders that are never one app's own: drives, Windows, Program Files, the user's profile and its main folders, and
    /// whatever contains them. A broken uninstall entry must not be able to name one.
    /// </summary>
    public static class FolderGuard
    {
        private static readonly Environment.SpecialFolder[] SharedFolders =
        [
            Environment.SpecialFolder.Windows,
            Environment.SpecialFolder.System,
            Environment.SpecialFolder.ProgramFiles,
            Environment.SpecialFolder.ProgramFilesX86,
            Environment.SpecialFolder.CommonProgramFiles,
            Environment.SpecialFolder.CommonProgramFilesX86,
            Environment.SpecialFolder.CommonApplicationData,
            Environment.SpecialFolder.UserProfile,
            Environment.SpecialFolder.ApplicationData,
            Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolder.MyDocuments,
            Environment.SpecialFolder.DesktopDirectory,
        ];

        public static bool IsShared(string path)
        {
            var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));

            if (Path.GetPathRoot(full) is not { } root || full.Length <= root.Length)
                return true;

            return IsInside(full, Environment.GetFolderPath(Environment.SpecialFolder.Windows))
                || SharedFolders.Select(Environment.GetFolderPath).Any(shared => IsInside(shared, full));
        }

        private static bool IsInside(string path, string folder)
        {
            if (path.Length == 0 || folder.Length == 0)
                return false;

            return path.Equals(folder, StringComparison.OrdinalIgnoreCase)
                || path.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        }
    }
}
