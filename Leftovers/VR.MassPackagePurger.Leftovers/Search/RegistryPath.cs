/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using Klocman.Tools;

using Microsoft.Win32;

namespace VR.MassPackagePurger.Leftovers.Search
{
    /// <summary>
    /// Registry keys by full path. Key names may contain "/", so <see cref="Path"/> must not take them apart.
    /// </summary>
    internal static class RegistryPath
    {
        /// <summary>
        /// Null when the key is missing or can't be read.
        /// </summary>
        public static RegistryKey? TryOpen(string path)
        {
            return RegistryTools.OpenRegistryKey(path, false, true);
        }

        public static bool Exists(string? path)
        {
            if (string.IsNullOrEmpty(path))
                return false;

            using var key = TryOpen(path);

            return key is not null;
        }

        public static string GetName(string path)
        {
            return path[(path.LastIndexOf('\\') + 1)..];
        }

        public static string GetParent(string path)
        {
            return path[..Math.Max(path.LastIndexOf('\\'), 0)];
        }
    }
}
