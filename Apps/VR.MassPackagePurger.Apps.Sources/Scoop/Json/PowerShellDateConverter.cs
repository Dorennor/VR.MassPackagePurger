/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace VR.MassPackagePurger.Apps.Sources.Scoop.Json
{
    /// <summary>
    /// PowerShell 7 writes an ISO date, Windows PowerShell "/Date(1640995200000)/" or { "value": "/Date(1640995200000)/" }.
    /// </summary>
    internal sealed partial class PowerShellDateConverter : JsonConverter<DateTimeOffset?>
    {
        public override DateTimeOffset? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var node = JsonNode.Parse(ref reader);

            if (node is JsonObject wrapped)
                node = wrapped["value"];

            if (node is not JsonValue value || !value.TryGetValue(out string? text))
                return null;

            var match = Milliseconds().Match(text);

            if (match.Success)
                return DateTimeOffset.FromUnixTimeMilliseconds(long.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture));

            if (DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                return date;

            return null;
        }

        public override void Write(Utf8JsonWriter writer, DateTimeOffset? value, JsonSerializerOptions options)
        {
            throw new NotSupportedException();
        }

        [GeneratedRegex(@"^/Date\((-?\d{1,14})")]
        private static partial Regex Milliseconds();
    }
}
