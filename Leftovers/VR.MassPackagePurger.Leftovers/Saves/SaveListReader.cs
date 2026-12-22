namespace VR.MassPackagePurger.Leftovers.Saves
{
    /// <summary>
    /// Reads the save list of Ludusavi (https://github.com/mtkennerly/ludusavi-manifest) game by game. It is written by a program,
    /// always with the same indentation, so its few forms are read directly.
    /// </summary>
    internal static class SaveListReader
    {
        private const int SectionLevel = 2;
        private const int EntryLevel = 4;
        private const int PropertyLevel = 6;

        public static IEnumerable<SaveGame> Read(IEnumerable<string> lines)
        {
            SaveGame? game = null;
            SavePlace? place = null;
            var section = string.Empty;
            var property = string.Empty;

            foreach (var line in lines)
            {
                var text = line.TrimStart(' ');
                var level = line.Length - text.Length;

                if (text.Length == 0 || text[0] == '#')
                    continue;

                if (level == 0)
                {
                    if (game is not null)
                        yield return game;

                    game = new(GetKey(text));
                    section = string.Empty;
                }
                else if (level == SectionLevel)
                {
                    section = GetKey(text);
                    place = null;
                }
                else if (section == "steam" && level == EntryLevel && text.StartsWith("id:", StringComparison.Ordinal))
                {
                    game!.SteamId = text[3..].Trim();
                }
                else if (section is "files" or "registry" && level == EntryLevel)
                {
                    place = new(GetKey(text));
                    game!.Places.Add(place);
                }
                else if (place is not null && level == PropertyLevel)
                {
                    property = GetKey(text);
                }
                else if (place is not null && level > PropertyLevel)
                {
                    ReadValue(place, property, text.TrimStart('-', ' '));
                }
            }

            if (game is not null)
                yield return game;
        }

        private static void ReadValue(SavePlace place, string property, string value)
        {
            const string system = "os:";

            if (property == "tags" && value == "save")
                place.HoldsSaves = true;
            else if (property == "when" && value.StartsWith(system, StringComparison.Ordinal))
                place.Systems.Add(value[system.Length..].Trim());
        }

        /// <summary>
        /// The text before the colon that ends the key, without its quotes.
        /// </summary>
        private static string GetKey(string text)
        {
            if (text[0] is not ('"' or '\''))
            {
                var colon = text.IndexOf(": ", StringComparison.Ordinal);

                if (colon < 0)
                    colon = text.TrimEnd().Length - 1;

                return text[..colon];
            }

            var quote = text[0];
            var end = text.LastIndexOf(quote);

            if (end <= 0)
                return text;

            var inner = text[1..end];

            if (quote == '\'')
                return inner.Replace("''", "'", StringComparison.Ordinal);

            return inner.Replace("\\\"", "\"", StringComparison.Ordinal).Replace(@"\\", @"\", StringComparison.Ordinal);
        }
    }
}
