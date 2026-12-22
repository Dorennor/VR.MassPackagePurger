/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Text.Json.Serialization;

namespace VR.MassPackagePurger.Apps.Sources.Scoop.Json
{
    /// <summary>
    /// What a manifest says about the programs of the app, for all machines or for one.
    /// </summary>
    internal class ScoopPrograms
    {
        [JsonPropertyName("env_add_path")]
        [JsonConverter(typeof(TextListConverter))]
        public string[]? EnvAddPath { get; set; }

        [JsonConverter(typeof(TextListConverter))]
        public string[]? Bin { get; set; }

        public string[][]? Shortcuts { get; set; }
    }
}
