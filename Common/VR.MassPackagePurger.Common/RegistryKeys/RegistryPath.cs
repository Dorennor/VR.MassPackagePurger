/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Security;

using Microsoft.Extensions.Logging;
using Microsoft.Win32;

using VR.MassPackagePurger.Logging;

namespace VR.MassPackagePurger.Common.RegistryKeys
{
    /// <summary>
    /// Registry keys by their full path; the root by its long or short name ("HKEY_LOCAL_MACHINE" or "HKLM").
    /// Key names may contain "/", so <see cref="Path"/> must not take them apart.
    /// </summary>
    public static class RegistryPath
    {
        /// <returns>Null when there is no such key.</returns>
        /// <exception cref="ArgumentException">The path does not start with a root key.</exception>
        public static RegistryKey? Open(string path, bool writable = false)
        {
            var (root, subPath) = Split(path);

            return root.OpenSubKey(subPath, writable);
        }

        /// <summary>
        /// Read-only; null also when the key may not be read.
        /// </summary>
        public static RegistryKey? TryOpen(string path)
        {
            try
            {
                return Open(path);
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or SecurityException or IOException)
            {
                AppLog.For(typeof(RegistryPath)).LogDebug("{Key} can't be opened: {Reason}", path, ex.Message);

                return null;
            }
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

        /// <summary>
        /// Opens the key for writing, and creates it if needed.
        /// </summary>
        public static RegistryKey Create(string path)
        {
            var (root, subPath) = Split(path);

            return root.CreateSubKey(subPath);
        }

        /// <summary>
        /// Deletes the key with everything in it; a missing key is fine.
        /// </summary>
        /// <exception cref="ArgumentException">The path is a root key or a key directly below one: never deleted.</exception>
        public static void Delete(string path)
        {
            var (root, subPath) = Split(path);

            if (!subPath.Contains('\\'))
                throw new ArgumentException("This key is too important to be deleted: " + path, nameof(path));

            root.DeleteSubKeyTree(subPath, false);
        }

        private static (RegistryKey Root, string SubPath) Split(string path)
        {
            var parts = path.Split('\\', 2);
            var subPath = string.Empty;

            if (parts.Length > 1)
                subPath = parts[1].Trim('\\');

            switch (parts[0].ToUpperInvariant())
            {
                case "HKEY_LOCAL_MACHINE" or "HKLM":
                    return (Registry.LocalMachine, subPath);

                case "HKEY_CURRENT_USER" or "HKCU":
                    return (Registry.CurrentUser, subPath);

                case "HKEY_CLASSES_ROOT" or "HKCR":
                    return (Registry.ClassesRoot, subPath);

                case "HKEY_USERS" or "HKUS" or "HKU":
                    return (Registry.Users, subPath);

                case "HKEY_CURRENT_CONFIG" or "HKCC":
                    return (Registry.CurrentConfig, subPath);

                default:
                    throw new ArgumentException("Not a registry path: " + path, nameof(path));
            }
        }
    }
}
