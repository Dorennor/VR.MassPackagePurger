using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace VR.MassPackagePurger.UI.Shared.Helpers.Converters
{
    /// <summary>
    /// Collapsed for null, Visible otherwise; with <see cref="Invert"/> the other way round.
    /// </summary>
    public class NullToVisibilityConverter : IValueConverter
    {
        public bool Invert { get; set; }

        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if ((value is null) != this.Invert)
                return Visibility.Collapsed;

            return Visibility.Visible;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}