using System.Globalization;

namespace VR.MassPackagePurger.ViewModels
{
    public static class SizeFormatter
    {
        private static readonly string[] Units = ["B", "KB", "MB", "GB", "TB"];

        public static string Format(long? bytes)
        {
            if (bytes is not { } value || value < 0)
                return string.Empty;

            double size = value;
            var unit = 0;

            while (size >= 1024 && unit < Units.Length - 1)
            {
                size /= 1024;
                unit++;
            }

            if (unit == 0)
                return string.Create(CultureInfo.CurrentCulture, $"{value} {Units[0]}");

            return string.Create(CultureInfo.CurrentCulture, $"{size:0.##} {Units[unit]}");
        }
    }
}