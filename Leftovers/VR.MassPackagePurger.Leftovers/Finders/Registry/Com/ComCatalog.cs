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
using VR.MassPackagePurger.Leftovers.Search;
using VR.MassPackagePurger.Logging;
using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Leftovers.Finders.Registry.Com
{
    /// <summary>
    /// All COM classes outside of Windows' own folder, read once for a search.
    /// </summary>
    internal sealed class ComCatalog
    {
        private readonly Dictionary<string, ComClass> classes = new(StringComparer.OrdinalIgnoreCase);

        public ComCatalog(IReadOnlyList<string> roots)
        {
            foreach (var root in roots)
            {
                this.ForEachKey($"{root}\\CLSID", this.ReadClass);
                this.ForEachKey($"{root}\\TypeLib", this.ReadTypeLibrary);
            }

            foreach (var root in roots)
                this.ForEachKey($"{root}\\Interface", this.ReadInterface);
        }

        public IReadOnlyCollection<ComClass> Classes => this.classes.Values;

        /// <summary>
        /// Windows' own classes share this part, and other keys carry no id.
        /// </summary>
        private static bool IsForeignId(string name)
        {
            return name.StartsWith('{') && !name.Contains("-0000-", StringComparison.Ordinal);
        }

        private static string? ReadDefault(RegistryKey key, string subKeyName)
        {
            using var subKey = key.OpenSubKey(subKeyName);

            return subKey?.GetText(null);
        }

        private void ForEachKey(string parentPath, Action<string, RegistryKey> read)
        {
            using var parent = RegistryPath.TryOpen(parentPath);

            foreach (var name in parent?.GetSubKeyNames() ?? [])
            {
                try
                {
                    using var key = parent!.OpenSubKey(name);

                    if (key is not null)
                        read(name, key);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
                {
                    AppLog.For(typeof(ComCatalog)).LogDebug("{Key}\\{Name} can't be read: {Reason}", parentPath, name, ex.Message);
                }
            }
        }

        private void ReadClass(string id, RegistryKey key)
        {
            if (!IsForeignId(id) || this.AddFile(id, ReadDefault(key, "InprocServer32")) is not { } found)
                return;

            foreach (var name in new[] { ReadDefault(key, "ProgID"), ReadDefault(key, "VersionIndependentProgID") })
            {
                if (!string.IsNullOrWhiteSpace(name))
                    found.ProgIds.Add(name);
            }
        }

        private void ReadTypeLibrary(string id, RegistryKey key)
        {
            if (!IsForeignId(id) || key.GetSubKeyNames().FirstOrDefault() is not { } version)
                return;

            this.AddFile(id, ReadDefault(key, $@"{version}\0\win32"));
            this.AddFile(id, ReadDefault(key, $@"{version}\0\win64"));
        }

        private void ReadInterface(string id, RegistryKey key)
        {
            if (ReadDefault(key, "ProxyStubClsid32") is { } classId && this.classes.TryGetValue(classId, out var found))
                found.InterfaceKeys.Add(key.Name);
        }

        /// <summary>
        /// Null when the file is unknown or belongs to Windows. It may be gone already: that is what leftovers are.
        /// </summary>
        private ComClass? AddFile(string id, string? file)
        {
            if (string.IsNullOrWhiteSpace(file) || FolderPath.Normalize(Environment.ExpandEnvironmentVariables(file)) is not { } path || SystemFolders.IsSystemPath(path))
                return null;

            if (!this.classes.TryGetValue(id, out var found))
            {
                found = new(id);
                this.classes.Add(id, found);
            }

            found.Files.Add(path);

            return found;
        }
    }
}
