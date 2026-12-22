/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Diagnostics;

using VR.MassPackagePurger.Common.Processes;
using VR.MassPackagePurger.Common.RegistryKeys;
using VR.MassPackagePurger.Startup.RunEntries;

namespace VR.MassPackagePurger.Startup
{
    public class StartupDefinitions : IStartupDefinitions
    {
        private readonly IProcessRunner processes;

        public StartupDefinitions(IProcessRunner processes)
        {
            this.processes = processes;
        }

        public void Open(IReadOnlyCollection<StartupEntry> entries)
        {
            if (entries.Any(entry => entry.Kind == StartupKind.ScheduledTask))
                this.Start("taskschd.msc", string.Empty);

            if (entries.Any(entry => entry.Kind == StartupKind.Service))
                this.Start("services.msc", string.Empty);

            foreach (var link in entries.OfType<RunEntry>().Where(entry => entry.IsLink))
                this.Start("explorer.exe", $"/select,\"{link.FullPath}\"");

            // Registry Editor shows one key at a time
            if (entries.FirstOrDefault(IsInRegistry) is { } first)
                RegistryEditor.Show(first.LocationPath);
        }

        private static bool IsInRegistry(StartupEntry entry)
        {
            return entry.Kind == StartupKind.BrowserHelper || entry is RunEntry { IsLink: false };
        }

        private void Start(string file, string arguments)
        {
            using var process = this.processes.Start(new ProcessStartInfo(file, arguments) { UseShellExecute = true });
        }
    }
}
