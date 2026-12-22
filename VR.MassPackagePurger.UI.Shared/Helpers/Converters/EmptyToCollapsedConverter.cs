using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace VR.MassPackagePurger.UI.Shared.Helpers.Converters
{
    /// <summary>
    /// Collapsed for null or empty strings; with <see cref="IsInverted"/>, visible only for them (placeholders).
    /// </summary>
    public class EmptyToCollapsedConverter : IValueConverter
    {
        public bool IsInverted { get; set; }

        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            var hasText = value is string text && !string.IsNullOrWhiteSpace(text);

            if (hasText != this.IsInverted)
                return Visibility.Visible;

            return Visibility.Collapsed;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}