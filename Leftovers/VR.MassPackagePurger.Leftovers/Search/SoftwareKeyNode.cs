/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Security;

using Microsoft.Extensions.Logging;
using Microsoft.Win32;

using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Common.RegistryKeys;
using VR.MassPackagePurger.Logging;

namespace VR.MassPackagePurger.Leftovers.Search
{
    /// <summary>
    /// A key below SOFTWARE with the folders its values name, read at most once in a search.
    /// </summary>
    internal sealed class SoftwareKeyNode
    {
        private static readonly HashSet<string> SharedKeys = new(StringComparer.OrdinalIgnoreCase)
        {
            "Microsoft", "Wow6432Node", "Windows", "Classes", "Clients", "RegisteredApplications",
        };

        private static readonly HashSet<string> FolderValues = new(StringComparer.OrdinalIgnoreCase)
        {
            "InstallDir", "Install_Dir", "Install Directory", "InstDir", "ApplicationPath", "Install folder", "Last Stable Install Path",
            "TARGETDIR", "JavaHome",
        };

        private static readonly HashSet<string> FileValues = new(StringComparer.OrdinalIgnoreCase)
        {
            "exe64", "exe32", "Executable", "PathToExe", "ExePath",
        };

        private static readonly HashSet<string> FileOrFolderValues = new(StringComparer.OrdinalIgnoreCase)
        {
            "Path", "Path64", "pth", "PlayerPath", "AppPath",
        };

        private readonly int depth;
        private bool isRead;
        private IReadOnlyList<SoftwareKeyNode> children = [];
        private IReadOnlyList<string> folders = [];

        /// <param name="depth">Levels of keys to read below this one.</param>
        public SoftwareKeyNode(string path, int depth)
        {
            this.Path = path;
            this.Name = RegistryPath.GetName(path);
            this.depth = depth;
        }

        public string Path { get; }

        public string Name { get; }

        public IReadOnlyList<SoftwareKeyNode> Children
        {
            get
            {
                this.Read();

                return this.children;
            }
        }

        /// <summary>
        /// Folders the key's values point to, normalized.
        /// </summary>
        public IReadOnlyList<string> Folders
        {
            get
            {
                this.Read();

                return this.folders;
            }
        }

        /// <summary>
        /// Directly below SOFTWARE: never a publisher's key.
        /// </summary>
        public static bool IsOfWindows(string name)
        {
            return SharedKeys.Contains(name) || name.Equals("Policies", StringComparison.OrdinalIgnoreCase);
        }

        private static IReadOnlyList<string> ReadFolders(RegistryKey key)
        {
            var paths = new List<string?>();
            var hasOther = false;

            foreach (var name in key.GetValueNames())
            {
                if (FolderValues.Contains(name))
                    paths.Add(key.GetText(name));
                else if (FileValues.Contains(name))
                    paths.Add(GetFolder(key.GetText(name)));
                else if (FileOrFolderValues.Contains(name))
                    paths.Add(GetFolderIfFile(key.GetText(name)));
                else
                    hasOther = true;
            }

            // The default value often holds the install folder
            if (hasOther)
                paths.Add(key.GetText(null));

            return [.. paths.Select(FolderPath.Normalize).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase)];
        }

        private static string? GetFolder(string? file)
        {
            return System.IO.Path.GetDirectoryName(FolderPath.Normalize(file));
        }

        private static string? GetFolderIfFile(string? path)
        {
            if (File.Exists(path))
                return GetFolder(path);

            return path;
        }

        private void Read()
        {
            if (this.isRead)
                return;

            this.isRead = true;

            using var key = RegistryPath.TryOpen(this.Path);

            if (key is null)
                return;

            try
            {
                this.folders = ReadFolders(key);

                if (this.depth > 0)
                {
                    this.children = [.. key.GetSubKeyNames()
                        .Where(name => !SharedKeys.Contains(name))
                        .Select(name => new SoftwareKeyNode($"{this.Path}\\{name}", this.depth - 1))];
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
            {
                AppLog.For(typeof(SoftwareKeyNode)).LogDebug("{Key} can't be read: {Reason}", this.Path, ex.Message);
            }
        }
    }
}