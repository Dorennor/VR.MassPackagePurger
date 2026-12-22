/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Text.Json.Serialization;

namespace VR.MassPackagePurger.Apps.Sources.Scoop.Json
{
    internal sealed class ScoopConfig
    {
        [JsonPropertyName("root_path")]
        public string? RootPath { get; set; }

        [JsonPropertyName("global_path")]
        public string? GlobalPath { get; set; }
    }
}
