/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Security;

using Klocman.Extensions;
using Klocman.Tools;

using VR.MassPackagePurger.Common.Errors;

namespace VR.MassPackagePurger.Startup.RunEntries
{
    public class RunEntrySource : IStartupSource
    {
        private readonly IReadOnlyList<RunLocation> locations;

        public RunEntrySource(IReadOnlyList<RunLocation> locations)
        {
            this.locations = locations;
        }

        public StartupKind Kind => StartupKind.Startup;

        public IReadOnlyList<StartupEntry> Read()
        {
            var entries = new List<StartupEntry>();

            foreach (var location in this.locations)
            {
                try
                {
                    if (location.IsFolder)
                        entries.AddRange(this.ReadFolder(location));
                    else
                        entries.AddRange(this.ReadKey(location));
                }
                catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException)
                {
                    ErrorReports.Report(location.Path, ex);
                }
            }

            return entries;
        }

        private List<RunEntry> ReadFolder(RunLocation location)
        {
            if (!Directory.Exists(location.Path))
                return [];

            return [.. Directory.GetFiles(location.Path)
                .Where(file => Path.GetExtension(file).Equals(".lnk", StringComparison.OrdinalIgnoreCase))
                .Select(file => RunEntry.FromLink(location, Path.GetFileName(file), this.locations))];
        }

        private List<RunEntry> ReadKey(RunLocation location)
        {
            var entries = new List<RunEntry>();
            using var key = RegistryTools.OpenRegistryKey(location.Path);

            if (key is null)
                return entries;

            foreach (var name in key.GetValueNames())
            {
                var command = key.GetStringSafe(name);

                if (!string.IsNullOrEmpty(command))
                    entries.Add(RunEntry.FromValue(location, name, command, this.locations));
            }

            return entries;
        }
    }
}
