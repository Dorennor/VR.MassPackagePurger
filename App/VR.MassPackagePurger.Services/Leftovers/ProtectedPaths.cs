using VR.MassPackagePurger.Interfaces.Leftovers;
using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.Models.Storage;

namespace VR.MassPackagePurger.Services.Leftovers
{
    /// <summary>
    /// Built-in list + Settings.ProtectedPaths, plus marker files: Vortex writes "__vortex_staging_folder" into every staging
    /// folder and "vortex.deployment*.json" into every folder it deploys mods to. BCU once offered a Vortex Fallout 4 folder
    /// as a leftover; these checks make that impossible.
    /// </summary>
    public class ProtectedPaths : IProtectedPaths
    {
        private const string VortexStagingMarker = "__vortex_staging_folder";
        private const string VortexDeploymentPattern = "vortex.deployment*.json";

        private static readonly KeyValuePair<string, string>[] WindowsProgramFolders =
        [
            new("ModifiableWindowsApps", "Windows: Xbox / Game Pass games (Gaming Services)"),
            new("WindowsPowerShell", "Windows PowerShell modules and scripts"),
            new("PackageManagement", "Windows PowerShell package providers"),
            new("Windows Security", "Windows Security"),
            new("Windows Defender Advanced Threat Protection", "Windows Defender"),
            new("Windows Portable Devices", "Windows"),
            new("Windows Sidebar", "Windows"),
            new("Windows Multimedia Platform", "Windows"),
            new("Microsoft Update Health Tools", "Windows Update"),
            new("MSBuild", "Windows / .NET build tools"),
        ];

        private readonly AppSettings settings;
        private readonly List<KeyValuePair<string, string>> builtIn;

        public ProtectedPaths(AppSettings settings, AppPaths appPaths)
        {
            this.settings = settings;

            var roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

            this.builtIn =
            [
                new(Path.Combine(roaming, "Vortex"), "Vortex data"),
                new(Path.Combine(local, "ModOrganizer"), "Mod Organizer 2 data"),
                new(Path.Combine(roaming, "ludusavi"), "Ludusavi settings"),
                new(appPaths.BaseDirectory, "Mass Package Purger"),
            ];

            // Folders Windows itself keeps in Program Files that BCU's name blacklist misses; they are often empty, so the
            // Program Files cleanup offered them as "very sure" leftovers.
            foreach (var programFiles in GetProgramFilesFolders())
            {
                foreach (var (name, why) in WindowsProgramFolders)
                    this.builtIn.Add(new(Path.Combine(programFiles, name), why));
            }
        }

        public IReadOnlyList<KeyValuePair<string, string>> BuiltIn => this.builtIn;

        public bool IsProtected(string path, out string reason)
        {
            reason = string.Empty;

            if (string.IsNullOrWhiteSpace(path))
                return false;

            var full = Normalize(path);

            foreach (var (protectedPath, why) in this.GetActiveFolders())
            {
                if (IsSameOrInside(full, protectedPath) || IsSameOrInside(protectedPath, full))
                {
                    reason = why;

                    return true;
                }
            }

            if (HasVortexMarker(full))
            {
                reason = "Vortex mod staging or deployment folder";

                return true;
            }

            return false;
        }

        private static IEnumerable<string> GetProgramFilesFolders()
        {
            return new[]
                {
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                }
                .Where(folder => folder.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase);
        }

        internal static bool IsSameOrInside(string path, string folder)
        {
            if (path.Equals(folder, StringComparison.OrdinalIgnoreCase))
                return true;

            return path.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        }

        private static string Normalize(string path)
        {
            try
            {
                return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return path.TrimEnd(Path.DirectorySeparatorChar);
            }
        }

        /// <summary>
        /// The path itself, any parent, or a direct child carries a Vortex marker ("D:\Vortex Mods" holds staging folders).
        /// </summary>
        private static bool HasVortexMarker(string path)
        {
            try
            {
                for (var directory = new DirectoryInfo(path); directory is not null; directory = directory.Parent)
                {
                    if (HasMarkerFile(directory))
                        return true;
                }

                var target = new DirectoryInfo(path);

                if (!target.Exists)
                    return false;

                foreach (var child in target.EnumerateDirectories())
                {
                    if (HasMarkerFile(child))
                        return true;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                // Unreadable folder: no evidence of a marker here.
            }

            return false;
        }

        private static bool HasMarkerFile(DirectoryInfo directory)
        {
            if (!directory.Exists)
                return false;

            try
            {
                if (File.Exists(Path.Combine(directory.FullName, VortexStagingMarker)))
                    return true;

                return directory.EnumerateFiles(VortexDeploymentPattern).Any();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                return false;
            }
        }

        private IEnumerable<KeyValuePair<string, string>> GetActiveFolders()
        {
            foreach (var (path, why) in this.builtIn)
            {
                if (!this.settings.DisabledBuiltInProtectedPaths.Contains(path, StringComparer.OrdinalIgnoreCase))
                    yield return new(Normalize(path), why);
            }

            foreach (var path in this.settings.ProtectedPaths)
            {
                if (!string.IsNullOrWhiteSpace(path))
                    yield return new(Normalize(Environment.ExpandEnvironmentVariables(path)), "your protected folder");
            }
        }
    }
}