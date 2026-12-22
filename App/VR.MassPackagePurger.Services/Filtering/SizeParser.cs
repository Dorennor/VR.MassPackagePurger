using System.Globalization;
using System.Text.RegularExpressions;

namespace VR.MassPackagePurger.Services.Filtering
{
    /// <summary>
    /// Reads a size typed by hand ("150", "150 MB", "1,5 GB", "2 ГБ"); without a unit it is megabytes.
    /// </summary>
    public static partial class SizeParser
    {
        private const int Step = 1024;
        private const int MaxIndex = 4;

        private static readonly Dictionary<string, long> Units = new(StringComparer.OrdinalIgnoreCase)
        {
            ["b"] = 1,
            ["б"] = 1,
            ["kb"] = 1024,
            ["k"] = 1024,
            ["кб"] = 1024,
            ["mb"] = 1024L * 1024,
            ["m"] = 1024L * 1024,
            ["мб"] = 1024L * 1024,
            ["gb"] = 1024L * 1024 * 1024,
            ["g"] = 1024L * 1024 * 1024,
            ["гб"] = 1024L * 1024 * 1024,
            ["o"] = 1,
            ["ko"] = 1024,
            ["mo"] = 1024L * 1024,
            ["go"] = 1024L * 1024 * 1024,
            ["to"] = 1024L * 1024 * 1024 * 1024,
            ["tb"] = 1024L * 1024 * 1024 * 1024,
            ["t"] = 1024L * 1024 * 1024 * 1024,
            ["тб"] = 1024L * 1024 * 1024 * 1024,
        };

        /// <summary>
        /// True with the bytes for a valid size; true with null for an empty text (no limit); false for anything else.
        /// </summary>
        public static bool TryParse(string? text, out long? bytes)
        {
            return TryParse(text, "MB", out bytes);
        }

        /// <summary>
        /// As <see cref="TryParse(string?, out long?)"/>, with <paramref name="defaultUnit"/> for a number typed without a unit.
        /// </summary>
        public static bool TryParse(string? text, string defaultUnit, out long? bytes)
        {
            bytes = null;

            if (string.IsNullOrWhiteSpace(text))
                return true;

            var match = SizePattern().Match(text.Trim());

            if (!match.Success)
                return false;

            var number = match.Groups["number"].Value.Replace(',', '.');

            if (!double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) || value < 0)
                return false;

            var unit = match.Groups["unit"].Value;
            var multiplier = Units[defaultUnit];

            if (unit.Length > 0 && !Units.TryGetValue(unit, out multiplier))
                return false;

            bytes = (long)Math.Round(value * multiplier);

            return true;
        }

        /// <summary>
        /// Splits a size into a short number and the biggest unit that keeps it at 1 or more: 1610612736 → ("1.5", 3). The unit is
        /// its place from bytes (0) to terabytes (4).
        /// </summary>
        public static (string Number, int Unit) Split(long bytes)
        {
            var unit = 0;
            double value = bytes;

            while (value >= Step && unit < MaxIndex)
            {
                value /= Step;
                unit++;
            }

            return (Math.Round(value, 2).ToString("0.##", CultureInfo.CurrentCulture), unit);
        }

        [GeneratedRegex(@"^(?<number>\d+(?:[.,]\d+)?)\s*(?<unit>[a-zа-яіїєґ]*)$", RegexOptions.IgnoreCase)]
        private static partial Regex SizePattern();
    }
}