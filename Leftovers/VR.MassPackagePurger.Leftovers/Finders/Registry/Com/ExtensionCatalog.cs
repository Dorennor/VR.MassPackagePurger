/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using Microsoft.Win32;

using VR.MassPackagePurger.Common.RegistryKeys;
using VR.MassPackagePurger.Leftovers.Search;

namespace VR.MassPackagePurger.Leftovers.Finders.Registry.Com
{
    /// <summary>
    /// What file extensions (".txt" and the like) refer to, read once for a search.
    /// </summary>
    internal sealed class ExtensionCatalog
    {
        private readonly ILookup<string, string> classKeys;
        private readonly ILookup<string, string> programKeys;

        public ExtensionCatalog(IReadOnlyList<string> roots)
        {
            var classes = new List<KeyValuePair<string, string>>();
            var programs = new List<KeyValuePair<string, string>>();

            foreach (var root in roots)
            {
                using var key = RegistryPath.TryOpen(root);

                foreach (var name in (key?.GetSubKeyNames() ?? []).Where(name => name.StartsWith('.')))
                {
                    using var extension = RegistryPath.TryOpen($"{root}\\{name}");

                    if (extension is null)
                        continue;

                    AddShellExtensions(extension, classes);
                    AddClass(extension, "PersistentHandler", classes);
                    AddPrograms(extension, programs);
                }
            }

            this.classKeys = classes.ToLookup(pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase);
            this.programKeys = programs.ToLookup(pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Keys below extensions whose default value is the class.
        /// </summary>
        public IEnumerable<string> GetKeysOfClass(string classId)
        {
            return this.classKeys[classId];
        }

        /// <summary>
        /// "Open with" keys that have a value named after the program.
        /// </summary>
        public IEnumerable<string> GetOpenWithKeys(string progId)
        {
            return this.programKeys[progId];
        }

        private static void AddShellExtensions(RegistryKey extension, List<KeyValuePair<string, string>> classes)
        {
            using var shellExtensions = extension.OpenSubKey("ShellEx");

            if (shellExtensions is null)
                return;

            foreach (var name in shellExtensions.GetSubKeyNames())
                AddClass(shellExtensions, name, classes);
        }

        private static void AddClass(RegistryKey parent, string name, List<KeyValuePair<string, string>> classes)
        {
            using var key = parent.OpenSubKey(name);

            if (key?.GetValue(null) is string classId)
                classes.Add(new(classId, key.Name));
        }

        private static void AddPrograms(RegistryKey extension, List<KeyValuePair<string, string>> programs)
        {
            using var openWith = extension.OpenSubKey("OpenWithProgIDs");

            if (openWith is not null)
                programs.AddRange(openWith.GetValueNames().Select(name => new KeyValuePair<string, string>(name, openWith.Name)));
        }
    }
}
