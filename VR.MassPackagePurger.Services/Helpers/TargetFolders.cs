using Klocman.Tools;

using UninstallTools;

using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Services.Helpers
{
    /// <summary>
    /// BCU's "uninstall by target": dropped / picked files, shortcuts and folders become the folders to look for apps in.
    /// </summary>
    public static class TargetFolders
    {
        /// <summary>
        /// Shortcuts are resolved, files give their folder, folders stay. System and known folders (Windows, Desktop...)
        /// are dropped, nested folders collapse into their parent.
        /// </summary>
        public static IReadOnlyList<string> Resolve(IEnumerable<string> paths)
        {
            var folders = new List<string>();

            foreach (var path in paths)
            {
                if (ResolveOne(path) is { } folder)
                    folders.Add(folder);
            }

            var distinct = folders
                .Select(folder => Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)))
                .Where(folder => !UninstallToolsGlobalConfig.IsSystemDirectory(folder) && !UninstallToolsGlobalConfig.IsKnownFolder(folder))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(folder => folder.Length)
                .ToList();

            var result = new List<string>();

            foreach (var folder in distinct)
            {
                if (!result.Any(parent => IsInside(parent, folder)))
                    result.Add(folder);
            }

            return result;
        }

        /// <summary>
        /// True when <paramref name="path"/> is <paramref name="folder"/> or lies under it.
        /// </summary>
        public static bool IsInside(string folder, string path)
        {
            if (string.IsNullOrWhiteSpace(folder) || string.IsNullOrWhiteSpace(path))
                return false;

            var parent = Path.TrimEndingDirectorySeparator(folder.Trim().Trim('"'));
            var child = Path.TrimEndingDirectorySeparator(path.Trim().Trim('"'));

            if (string.Equals(parent, child, StringComparison.OrdinalIgnoreCase))
                return true;

            return child.StartsWith(parent + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        }

        private static string? ResolveOne(string path)
        {
            var current = path.Trim().Trim('"');

            // A shortcut may point to another shortcut; a few hops are plenty.
            for (var hop = 0; hop < 4 && current.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase); hop++)
            {
                if (!File.Exists(current) || Shortcut.ResolveTarget(current) is not { Length: > 0 } target)
                    return null;

                current = target;
            }

            if (Directory.Exists(current))
                return current;

            if (File.Exists(current))
                return Path.GetDirectoryName(current);

            // A command line with arguments ("C:\App\app.exe" -x).
            try
            {
                var file = ProcessTools.SeparateArgsFromCommand(current).FileName;

                if (Directory.Exists(file))
                    return file;

                if (File.Exists(file))
                    return Path.GetDirectoryName(file);
            }
            catch (Exception ex) when (ex is ArgumentException or FormatException or IOException)
            {
                return null;
            }

            return null;
        }
    }
}