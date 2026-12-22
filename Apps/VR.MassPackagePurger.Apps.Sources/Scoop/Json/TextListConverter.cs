/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace VR.MassPackagePurger.Apps.Sources.Scoop.Json
{
    /// <summary>
    /// Manifests write "a", ["a", "b"] or [["a", "alias"], "b"]: always the first text of each item.
    /// </summary>
    internal sealed class TextListConverter : JsonConverter<string[]>
    {
        public override string[] Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var node = JsonNode.Parse(ref reader);

            if (node is JsonArray items)
                return [.. items.Select(GetFirstText).OfType<string>()];

            if (GetFirstText(node) is { } text)
                return [text];

            throw new JsonException("Expected a text or a list of texts.");
        }

        public override void Write(Utf8JsonWriter writer, string[] value, JsonSerializerOptions options)
        {
            throw new NotSupportedException();
        }

        private static string? GetFirstText(JsonNode? node)
        {
            if (node is JsonArray items)
                return items.Select(GetFirstText).FirstOrDefault(text => text is not null);

            if (node is JsonValue value && value.TryGetValue(out string? text))
                return text;

            return null;
        }
    }
}
