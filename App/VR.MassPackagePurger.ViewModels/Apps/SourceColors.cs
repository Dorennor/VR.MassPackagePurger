using System.Windows.Media;

using VR.MassPackagePurger.Models.Apps;

namespace VR.MassPackagePurger.ViewModels.Apps
{
    /// <summary>
    /// One color per app source, used for the badges in the list and the dots in the filter pane. Mid-tone colors that read
    /// on both the dark and the light theme.
    /// </summary>
    public static class SourceColors
    {
        private static readonly Dictionary<AppSource, Color> Colors = new()
        {
            [AppSource.Registry] = Color.FromRgb(0x4F, 0x8E, 0xF7),
            [AppSource.Msi] = Color.FromRgb(0x7C, 0x8A, 0xA5),
            [AppSource.Steam] = Color.FromRgb(0x3E, 0xA6, 0xE0),
            [AppSource.Store] = Color.FromRgb(0xA9, 0x70, 0xFF),
            [AppSource.Chocolatey] = Color.FromRgb(0xD9, 0x82, 0x2B),
            [AppSource.Scoop] = Color.FromRgb(0x3B, 0xB2, 0x73),
            [AppSource.Oculus] = Color.FromRgb(0x8E, 0x8E, 0x93),
            [AppSource.Script] = Color.FromRgb(0xD6, 0xA6, 0x2C),
            [AppSource.WindowsFeature] = Color.FromRgb(0x2A, 0xA1, 0x98),
            [AppSource.WindowsUpdate] = Color.FromRgb(0x5A, 0xB4, 0xE8),
            [AppSource.Orphan] = Color.FromRgb(0xF2, 0x5F, 0x5C),
            [AppSource.Unknown] = Color.FromRgb(0x8E, 0x8E, 0x93),
        };

        private static readonly Dictionary<AppSource, SolidColorBrush> Brushes = Colors.ToDictionary(pair => pair.Key, pair => Freeze(pair.Value, 255));

        private static readonly Dictionary<AppSource, SolidColorBrush> SoftBrushes = Colors.ToDictionary(pair => pair.Key, pair => Freeze(pair.Value, 46));

        public static SolidColorBrush Get(AppSource source)
        {
            return Brushes.GetValueOrDefault(source, Brushes[AppSource.Unknown]);
        }

        /// <summary>
        /// The same color, mostly transparent: badge background.
        /// </summary>
        public static SolidColorBrush GetSoft(AppSource source)
        {
            return SoftBrushes.GetValueOrDefault(source, SoftBrushes[AppSource.Unknown]);
        }

        private static SolidColorBrush Freeze(Color color, byte alpha)
        {
            var brush = new SolidColorBrush(Color.FromArgb(alpha, color.R, color.G, color.B));
            brush.Freeze();

            return brush;
        }
    }
}