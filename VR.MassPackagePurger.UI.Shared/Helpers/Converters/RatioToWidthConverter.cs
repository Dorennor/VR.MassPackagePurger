using System.Globalization;
using System.Windows.Data;

namespace VR.MassPackagePurger.UI.Shared.Helpers.Converters
{
    /// <summary>
    /// [ratio 0..1, available width] → bar width.
    /// </summary>
    public class RatioToWidthConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object? parameter, CultureInfo culture)
        {
            if (values.Length < 2 || values[0] is not double ratio || values[1] is not double width || double.IsNaN(width))
                return 0.0;

            return Math.Clamp(ratio, 0, 1) * width;
        }

        public object[] ConvertBack(object? value, Type[] targetTypes, object? parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}