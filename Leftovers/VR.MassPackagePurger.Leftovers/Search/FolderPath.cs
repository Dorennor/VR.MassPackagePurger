/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using Klocman.Tools;

namespace VR.MassPackagePurger.Leftovers.Search
{
    /// <summary>
    /// Compares paths folder by folder: "C:\Apps\Studio Two" is not inside "C:\Apps\Studio".
    /// </summary>
    internal static class FolderPath
    {
        /// <summary>
        /// The full path without quotes and trailing separators; null when it is no full path, so it never matches.
        /// </summary>
        public static string? Normalize(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return null;

            var trimmed = PathTools.NormalizePath(path);

            if (trimmed.EndsWith(Path.VolumeSeparatorChar))
                trimmed += Path.DirectorySeparatorChar;

            if (trimmed.Contains('\0') || !Path.IsPathFullyQualified(trimmed))
                return null;

            return Path.TrimEndingDirectorySeparator(Path.GetFullPath(trimmed));
        }

        /// <summary>
        /// Both normalized. The folder itself counts as inside.
        /// </summary>
        public static bool IsInside(string? folder, string? path)
        {
            if (folder is null || path is null || !path.StartsWith(folder, StringComparison.OrdinalIgnoreCase))
                return false;

            return path.Length == folder.Length || path[folder.Length] == Path.DirectorySeparatorChar || Path.EndsInDirectorySeparator(folder);
        }
    }
}
