using System.Text.Json;
using System.Text.Json.Nodes;

using VR.MassPackagePurger.Models.Settings;

namespace VR.MassPackagePurger.Services.Settings
{
    /// <summary>
    /// Reads settings value by value when one of them can't be read: that one gets its default, the others stay.
    /// </summary>
    internal static class SettingsReader
    {
        private static readonly JsonDocumentOptions DocumentOptions = new() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip };

        /// <param name="skipped">Where the unreadable values are, "$.Filters.Size" for example.</param>
        /// <returns>Null when the text is no settings at all.</returns>
        public static AppSettings? Read(string json, JsonSerializerOptions options, out IReadOnlyList<string> skipped)
        {
            var paths = new List<string>();
            skipped = paths;

            try
            {
                var root = JsonNode.Parse(json, null, DocumentOptions);

                // Each round takes one value out, so it ends
                while (root is JsonObject)
                {
                    try
                    {
                        return root.Deserialize<AppSettings>(options);
                    }
                    catch (JsonException ex) when (Find(root, ex.Path ?? string.Empty) is { } value)
                    {
                        paths.Add(value.Path);
                        value.Remove();
                    }
                }
            }
            catch (Exception ex) when (ex is JsonException or ArgumentException)
            {
                // Damaged file, or the same name twice
            }

            return null;
        }

        /// <summary>
        /// The value at the path, or the closest one around it.
        /// </summary>
        private static JsonPlace? Find(JsonNode node, string path)
        {
            var places = new List<JsonPlace>();

            if (node is JsonObject values)
                places.AddRange(values.Select(pair => new JsonPlace(GetPath(node, pair.Key), pair.Value, () => values.Remove(pair.Key))));
            else if (node is JsonArray items)
                places.AddRange(items.Select((item, index) => new JsonPlace($"{node.GetPath()}[{index}]", item, () => items.RemoveAt(index))));

            var place = places.Find(place => IsAt(path, place.Path));

            if (place?.Value is null)
                return place;

            return Find(place.Value, path) ?? place;
        }

        /// <summary>
        /// As the serializer writes it in its errors: names with special characters in brackets.
        /// </summary>
        private static string GetPath(JsonNode parent, string name)
        {
            if (name.AsSpan().ContainsAny(". '/\"[]()\t\n\r\f\b\\\u0085\u2028\u2029"))
                return $"{parent.GetPath()}['{name}']";

            return $"{parent.GetPath()}.{name}";
        }

        private static bool IsAt(string path, string place)
        {
            return path.StartsWith(place, StringComparison.OrdinalIgnoreCase) && (path.Length == place.Length || path[place.Length] is '.' or '[');
        }
    }
}
