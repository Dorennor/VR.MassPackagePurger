using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace VR.MassPackagePurger.UI.Shared.Helpers.Converters
{
    /// <summary>
    /// Collapsed for true, Visible for false.
    /// </summary>
    public class InverseBoolToVisibilityConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is true)
                return Visibility.Collapsed;

            return Visibility.Visible;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}