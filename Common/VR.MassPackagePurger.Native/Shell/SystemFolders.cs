/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using Windows.Win32;

namespace VR.MassPackagePurger.Native.Shell
{
    /// <summary>
    /// Folders that belong to Windows, to all programs or to the user, never to one app.
    /// </summary>
    public static class SystemFolders
    {
        private static readonly HashSet<string> SharedNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "Microsoft", "Microsoft Games", "Temp", "Programs", "Common", "Common Files", "Clients", "Downloads",
            "Desktop", "Internet Explorer", "Windows", "Windows NT", "Windows Photo Viewer", "Windows Mail",
            "Windows Defender", "Windows Media Player", "Uninstall Information", "Reference Assemblies",
            "InstallShield Installation Information", "Installer", "winsxs", "WindowsApps", "DirectX", "DirectXRedist",
        };

        private static readonly string Downloads = Normalize(WindowsFolders.Downloads ?? string.Empty);

        private static readonly HashSet<string> Known = Collect([.. WindowsFolders.GetAll(), Downloads]);

        private static readonly HashSet<string> Personal = Collect(
        [
            .. Known,
            .. new[]
            {
                PInvoke.FOLDERID_AppCaptures, PInvoke.FOLDERID_CameraRoll, PInvoke.FOLDERID_Contacts, PInvoke.FOLDERID_Links,
                PInvoke.FOLDERID_LocalAppDataLow, PInvoke.FOLDERID_Objects3D, PInvoke.FOLDERID_Playlists, PInvoke.FOLDERID_PublicDownloads,
                PInvoke.FOLDERID_RecordedCalls, PInvoke.FOLDERID_SavedGames, PInvoke.FOLDERID_SavedPictures, PInvoke.FOLDERID_SavedSearches,
                PInvoke.FOLDERID_UserProgramFiles,
            }.Select(id => WindowsFolders.TryGet(id) ?? string.Empty),
        ]);

        /// <summary>
        /// Marked as a system folder, or <see cref="IsSystemPath"/>. A folder that is gone is judged by its path alone.
        /// </summary>
        public static bool IsSystem(DirectoryInfo folder)
        {
            if (folder.Exists && folder.Attributes.HasFlag(FileAttributes.System))
                return true;

            return IsSystemPath(folder.FullName);
        }

        /// <summary>
        /// In the Windows folder or in Downloads, or with a name many programs share ("Common Files").
        /// </summary>
        public static bool IsSystemPath(string path)
        {
            var folder = Normalize(path);

            return folder.StartsWith(WindowsFolders.WindowsDirectory, StringComparison.OrdinalIgnoreCase)
                || Downloads.Length > 0 && IsSameOrInside(Downloads, folder)
                || SharedNames.Contains(Path.GetFileName(folder));
        }

        /// <summary>
        /// One of the folders Windows itself knows, such as Program Files, AppData or Documents.
        /// </summary>
        public static bool IsKnown(string path)
        {
            return Known.Contains(Normalize(path));
        }

        /// <summary>
        /// A drive, one of the folders Windows knows (also the lesser ones, such as Saved Games), or a parent of one:
        /// deleting it would take more than an app.
        /// </summary>
        public static bool HoldsKnownFolder(string path)
        {
            var folder = Normalize(path);

            return Path.GetPathRoot(folder) == folder || Personal.Any(known => IsSameOrInside(folder, known));
        }

        private static HashSet<string> Collect(IEnumerable<string> paths)
        {
            return paths.Where(Path.IsPathFullyQualified).Select(Normalize).ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        private static string Normalize(string path)
        {
            if (!Path.IsPathFullyQualified(path))
                return path;

            return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        }

        private static bool IsSameOrInside(string folder, string path)
        {
            if (path.Equals(folder, StringComparison.OrdinalIgnoreCase))
                return true;

            return path.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        }
    }
}
