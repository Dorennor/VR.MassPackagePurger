/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Apps.Sources.Scoop.Json
{
    /// <summary>
    /// The output of "scoop export" since July 2022.
    /// </summary>
    internal sealed class ScoopExport
    {
        public ScoopExportApp[]? Apps { get; set; }
    }
}
