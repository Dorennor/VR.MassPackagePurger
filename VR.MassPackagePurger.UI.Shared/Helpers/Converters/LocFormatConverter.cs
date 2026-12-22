using System.Globalization;
using System.Windows.Data;

using VR.MassPackagePurger.ViewModels.Helpers;

namespace VR.MassPackagePurger.UI.Shared.Helpers.Converters
{
    /// <summary>
    /// Formats the bound value with the localized string whose key is the converter parameter ("Remove {0} items").
    /// </summary>
    public class LocFormatConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return Loc.Format(parameter as string ?? string.Empty, value);
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}