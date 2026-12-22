using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Leftovers.Scoring;

namespace VR.MassPackagePurger.Leftovers.Places
{
    /// <summary>
    /// How an app's programs are called: "EADesktop.exe" of the EA app keeps its data in "EADesktop".
    /// </summary>
    public static class ProgramNames
    {
        /// <summary>
        /// Shorter names are too common.
        /// </summary>
        private const int MinimumLength = 4;

        /// <summary>
        /// "EA Desktop\13.8\EA Desktop\EADesktop.exe" is the deepest of the known ones.
        /// </summary>
        private static readonly EnumerationOptions Options = new() { RecurseSubdirectories = true, MaxRecursionDepth = 2, IgnoreInaccessible = true };

        /// <summary>
        /// Of the app's own folder, or of the one with its uninstaller when the app doesn't say where it is.
        /// </summary>
        /// <returns>As <see cref="NameKey"/>.</returns>
        public static IReadOnlySet<string> Read(LeftoverApp app)
        {
            return Read(app.InstallLocation ?? app.UninstallerLocation);
        }

        internal static IReadOnlySet<string> Read(string? folder)
        {
            var path = FolderPath.Normalize(folder);

            if (path is null || !Directory.Exists(path))
                return new HashSet<string>();

            try
            {
                return Directory.EnumerateFiles(path, "*.exe", Options)
                    .Select(file => NameKey.Create(Path.GetFileNameWithoutExtension(file)))
                    .Where(name => name.Length >= MinimumLength)
                    .ToHashSet(StringComparer.Ordinal);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return new HashSet<string>();
            }
        }
    }
}
