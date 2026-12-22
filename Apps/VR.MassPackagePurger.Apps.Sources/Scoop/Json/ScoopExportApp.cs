/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Apps.Sources.Scoop.Json
{
    internal sealed class ScoopExportApp
    {
        public string? Name { get; set; }

        public string? Version { get; set; }

        public DateTimeOffset? Updated { get; set; }

        public string? Info { get; set; }
    }
}
