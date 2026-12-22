using System.Text.RegularExpressions;

namespace VR.MassPackagePurger.Leftovers.Scoring
{
    /// <summary>
    /// A name with the number at its end apart: "Rider2025.3", "FileZilla 3", "foobar2000-v2".
    /// </summary>
    /// <param name="Number">Empty when it ends in none.</param>
    public sealed partial record NumberedName(string Text, string Number)
    {
        public static NumberedName Split(string name)
        {
            var match = NumberAtEnd().Match(name);

            if (!match.Success)
                return new(name, string.Empty);

            return new(match.Groups["text"].Value, match.Groups["number"].Value);
        }

        /// <summary>
        /// "4.2" is version 4.2.1, but not 4.20.
        /// </summary>
        public static bool IsVersion(string number, string? version)
        {
            return number.Length > 0 && version is not null && (version + '.').StartsWith(number + '.', StringComparison.Ordinal);
        }

        /// <summary>
        /// Too long for a version or a sequel: Ren'Py adds the time to the name of a game, "Typical-1528877933".
        /// </summary>
        public static bool IsTime(string number)
        {
            const int shortestTime = 9;

            return number.Length >= shortestTime && !number.Contains('.');
        }

        [GeneratedRegex(@"^(?=.*[^\d\s._-])(?<text>.*?[^\s._-])[\s._-]*?(?:(?<=[\s._-])[vV])?(?<![\d.])(?<number>\d+(?:\.\d+)*)$")]
        private static partial Regex NumberAtEnd();
    }
}