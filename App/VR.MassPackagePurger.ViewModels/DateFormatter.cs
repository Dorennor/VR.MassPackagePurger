using System.Globalization;

namespace VR.MassPackagePurger.ViewModels
{
    /// <summary>
    /// One way to write dates in every window; the text also sorts by time.
    /// </summary>
    public static class DateFormatter
    {
        public static string Format(DateTime date, bool hasTime)
        {
            if (hasTime)
                return date.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

            return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }
    }
}