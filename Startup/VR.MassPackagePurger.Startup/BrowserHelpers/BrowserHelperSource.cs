/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Security;

using Klocman.Extensions;
using Klocman.Tools;

using VR.MassPackagePurger.Common.Errors;

namespace VR.MassPackagePurger.Startup.BrowserHelpers
{
    public class BrowserHelperSource : IStartupSource
    {
        private readonly IReadOnlyList<BrowserHelperLocation> locations;

        public BrowserHelperSource(IReadOnlyList<BrowserHelperLocation> locations)
        {
            this.locations = locations;
        }

        public StartupKind Kind => StartupKind.BrowserHelper;

        public IReadOnlyList<StartupEntry> Read()
        {
            var entries = new List<StartupEntry>();

            foreach (var location in this.locations)
            {
                try
                {
                    entries.AddRange(ReadKey(location, location.Path, true));
                    entries.AddRange(ReadKey(location, Path.Combine(location.Path, BrowserHelperEntry.DisabledKeyName), false));
                }
                catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException)
                {
                    ErrorReports.Report(location.Path, ex);
                }
            }

            return entries;
        }

        private static List<BrowserHelperEntry> ReadKey(BrowserHelperLocation location, string path, bool isEnabled)
        {
            using var key = RegistryTools.OpenRegistryKey(path);

            if (key is null)
                return [];

            return [.. key.GetSubKeyNames().Select(classId => ReadEntry(location, classId, isEnabled)).OfType<BrowserHelperEntry>()];
        }

        /// <summary>
        /// Null for a class that isn't registered (also the subkey with the disabled ones).
        /// </summary>
        private static BrowserHelperEntry? ReadEntry(BrowserHelperLocation location, string classId, bool isEnabled)
        {
            foreach (var classPath in location.ClassPaths)
            {
                using var classKey = RegistryTools.OpenRegistryKey(Path.Combine(classPath, classId));
                var name = classKey?.GetStringSafe(null);

                if (classKey is null || string.IsNullOrEmpty(name))
                    continue;

                using var server = classKey.OpenSubKey("InProcServer32") ?? classKey.OpenSubKey("InProcServer");

                return new BrowserHelperEntry(location, classId, name, server?.GetStringSafe(null), isEnabled);
            }

            return null;
        }
    }
}
