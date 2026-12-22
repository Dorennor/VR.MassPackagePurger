/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Text.Json;
using System.Text.RegularExpressions;

using VR.MassPackagePurger.Apps.Sources.Scoop.Json;

namespace VR.MassPackagePurger.Apps.Sources.Scoop
{
    /// <summary>
    /// Reads the output of "scoop export": JSON, or a line "name (v:1.2) *global* [bucket]" per app from old versions.
    /// </summary>
    internal static partial class ScoopList
    {
        private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { Converters = { new PowerShellDateConverter() } };

        public static IReadOnlyList<ScoopApp> Parse(string output)
        {
            var text = output.Trim();

            if (text.StartsWith('{'))
                return ParseJson(text);

            return [.. Line().Matches(text).Select(CreateFromLine)];
        }

        private static List<ScoopApp> ParseJson(string text)
        {
            ScoopExport? export;

            try
            {
                export = JsonSerializer.Deserialize<ScoopExport>(text, Options);
            }
            catch (JsonException ex)
            {
                throw new InvalidDataException("Scoop's list can't be read. Try updating Scoop.", ex);
            }

            return [.. (export?.Apps ?? []).Where(app => !string.IsNullOrEmpty(app.Name)).Select(CreateFromJson)];
        }

        private static ScoopApp CreateFromJson(ScoopExportApp app)
        {
            var isGlobal = app.Info?.Contains("Global install", StringComparison.OrdinalIgnoreCase) == true;

            return new(app.Name!, app.Version, isGlobal, app.Updated?.LocalDateTime ?? default);
        }

        private static ScoopApp CreateFromLine(Match line)
        {
            var version = line.Groups["version"].Value;

            return new(line.Groups["name"].Value, version, line.Value.Contains("*global*", StringComparison.Ordinal), default);
        }

        [GeneratedRegex(@"^[ \t]*(?<name>[^\s:""]+)(?:[ \t]+\(v:(?<version>[^)\r\n]*)\))?[^\r\n]*", RegexOptions.Multiline)]
        private static partial Regex Line();
    }
}
