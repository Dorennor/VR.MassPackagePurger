/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Apps.Sources.Scoop.Json
{
    /// <summary>
    /// manifest.json of an installed app.
    /// </summary>
    internal sealed class ScoopManifest : ScoopPrograms
    {
        public string? Homepage { get; set; }

        public Dictionary<string, ScoopPrograms>? Architecture { get; set; }
    }
}
