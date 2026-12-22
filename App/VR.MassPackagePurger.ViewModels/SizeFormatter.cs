using System.Globalization;

namespace VR.MassPackagePurger.ViewModels
{
    public static class SizeFormatter
    {
        /// <summary>
        /// From bytes to terabytes, as written in the language of the app.
        /// </summary>
        public static IReadOnlyList<string> Units => Loc.Get("Size_Units").Split(' ');

        public static string Format(long? bytes)
        {
            if (bytes is not { } value || value < 0)
                return string.Empty;

            var units = Units;
            double size = value;
            var unit = 0;

            while (size >= 1024 && unit < units.Count - 1)
            {
                size /= 1024;
                unit++;
            }

            if (unit == 0)
                return string.Create(CultureInfo.CurrentCulture, $"{value} {units[0]}");

            return string.Create(CultureInfo.CurrentCulture, $"{size:0.##} {units[unit]}");
        }
    }
}