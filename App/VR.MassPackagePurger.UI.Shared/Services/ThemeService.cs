using System.Windows;
using System.Windows.Media;

using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.ViewModels.Settings;

using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace VR.MassPackagePurger.UI.Shared.Services
{
    public class ThemeService : IThemeService
    {
        private static readonly Dictionary<AccentPreset, Color> Accents = new()
        {
            [AccentPreset.Teal] = Color.FromRgb(0x14, 0xB8, 0xA6),
            [AccentPreset.Violet] = Color.FromRgb(0x8B, 0x5C, 0xF6),
            [AccentPreset.Coral] = Color.FromRgb(0xF2, 0x6D, 0x5B),
            [AccentPreset.Blue] = Color.FromRgb(0x3B, 0x82, 0xF6),
            [AccentPreset.Amber] = Color.FromRgb(0xF5, 0x9E, 0x0B),
        };

        /// <summary>
        /// WPF-UI paints these controls in another shade of the accent than buttons.
        /// </summary>
        private static readonly string[] AccentKeys =
        [
            "CheckBoxCheckBackgroundFillChecked", "ToggleSwitchFillOn", "ToggleSwitchStrokeOn", "ProgressRingForegroundThemeBrush", "ProgressBarForeground",
            "ComboBoxItemPillFillBrush", "ListViewItemPillFillBrush", "SliderThumbBackground", "TextControlFocusedBorderBrush", "RadioButtonOuterEllipseCheckedStroke",
            "InfoBarInformationalSeverityIconBackground",
        ];

        private Window? watchedWindow;
        private AccentPreset accent = AccentPreset.Teal;
        private bool colorBlind;

        public void Apply(Window window, AppTheme theme, AccentPreset accent)
        {
            this.accent = accent;

            if (theme == AppTheme.System)
            {
                if (this.watchedWindow is null)
                {
                    // The watcher re-applies the Windows theme (and accent) on change; ours goes back on top right after.
                    SystemThemeWatcher.Watch(window, WindowBackdropType.None, false);
                    ApplicationThemeManager.Changed += this.OnThemeChanged;
                    this.watchedWindow = window;
                }

                ApplicationThemeManager.ApplySystemTheme(false);
                this.ApplyAccent();

                return;
            }

            if (this.watchedWindow is not null)
            {
                SystemThemeWatcher.UnWatch(this.watchedWindow);
                ApplicationThemeManager.Changed -= this.OnThemeChanged;
                this.watchedWindow = null;
            }

            var applicationTheme = ApplicationTheme.Dark;

            if (theme == AppTheme.Light)
                applicationTheme = ApplicationTheme.Light;

            ApplicationThemeManager.Apply(applicationTheme, WindowBackdropType.None, false);
            this.ApplyAccent();
        }

        /// <summary>
        /// The app's own surface colors (see App.xaml), swapped for the light theme.
        /// </summary>
        private static void ApplyPalette(bool isLight)
        {
            var resources = Application.Current.Resources;

            if (isLight)
            {
                resources["AppBackgroundBrush"] = Solid(0xF3, 0xF4, 0xF7);
                resources["SurfaceBrush"] = Solid(0xFF, 0xFF, 0xFF);
                resources["SurfaceRaisedBrush"] = Solid(0xF6, 0xF7, 0xF9);
                resources["SurfaceBorderBrush"] = Solid(0xE2, 0xE5, 0xEB);
                resources["RowHoverBrush"] = Solid(0xF1, 0xF3, 0xF6);
                resources["RowSelectedBrush"] = Solid(0xE7, 0xEA, 0xF0);

                return;
            }

            resources["AppBackgroundBrush"] = Solid(0x0F, 0x11, 0x15);
            resources["SurfaceBrush"] = Solid(0x16, 0x19, 0x1F);
            resources["SurfaceRaisedBrush"] = Solid(0x1D, 0x21, 0x29);
            resources["SurfaceBorderBrush"] = Solid(0x26, 0x2B, 0x35);
            resources["RowHoverBrush"] = Solid(0x1D, 0x21, 0x29);
            resources["RowSelectedBrush"] = Solid(0x24, 0x2A, 0x34);
        }

        public void Preview(AppTheme theme, AccentPreset accent)
        {
            this.accent = accent;

            if (theme == AppTheme.System)
            {
                ApplicationThemeManager.ApplySystemTheme(false);
                this.ApplyAccent();

                return;
            }

            var applicationTheme = ApplicationTheme.Dark;

            if (theme == AppTheme.Light)
                applicationTheme = ApplicationTheme.Light;

            ApplicationThemeManager.Apply(applicationTheme, WindowBackdropType.None, false);
            this.ApplyAccent();
        }

        public void SetColorBlind(bool colorBlind)
        {
            this.colorBlind = colorBlind;
            this.ApplyHighlights(ApplicationThemeManager.GetAppTheme() == ApplicationTheme.Light);
        }

        /// <summary>
        /// Name colors of highlighted rows (BCU list colors); darker on the light theme. The color-blind set uses the
        /// Okabe–Ito colors, which stay apart for red-green color blindness.
        /// </summary>
        private void ApplyHighlights(bool isLight)
        {
            var resources = Application.Current.Resources;
            resources["HighlightMissingBrush"] = Solid(0x80, 0x86, 0x91);

            if (this.colorBlind && isLight)
            {
                resources["HighlightVerifiedBrush"] = Solid(0x00, 0x72, 0xB2);
                resources["HighlightUnverifiedBrush"] = Solid(0xD5, 0x5E, 0x00);
                resources["HighlightSpecialBrush"] = Solid(0xA8, 0x4C, 0x8A);
                resources["HighlightUnregisteredBrush"] = Solid(0x8A, 0x6D, 0x00);

                return;
            }

            if (this.colorBlind)
            {
                resources["HighlightVerifiedBrush"] = Solid(0x56, 0xB4, 0xE9);
                resources["HighlightUnverifiedBrush"] = Solid(0xE6, 0x9F, 0x00);
                resources["HighlightSpecialBrush"] = Solid(0xCC, 0x79, 0xA7);
                resources["HighlightUnregisteredBrush"] = Solid(0xF0, 0xE4, 0x42);

                return;
            }

            if (isLight)
            {
                resources["HighlightVerifiedBrush"] = Solid(0x2E, 0x7D, 0x32);
                resources["HighlightUnverifiedBrush"] = Solid(0x1D, 0x5F, 0xBF);
                resources["HighlightSpecialBrush"] = Solid(0x86, 0x3F, 0xB5);
                resources["HighlightUnregisteredBrush"] = Solid(0xB2, 0x5A, 0x00);

                return;
            }

            resources["HighlightVerifiedBrush"] = Solid(0x6C, 0xCB, 0x5F);
            resources["HighlightUnverifiedBrush"] = Solid(0x60, 0xA5, 0xFA);
            resources["HighlightSpecialBrush"] = Solid(0xC7, 0x92, 0xEA);
            resources["HighlightUnregisteredBrush"] = Solid(0xF2, 0x8B, 0x4B);
        }

        private static SolidColorBrush Solid(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();

            return brush;
        }

        private void OnThemeChanged(ApplicationTheme currentApplicationTheme, Color systemAccent)
        {
            this.ApplyAccent();
        }

        private void ApplyAccent()
        {
            var theme = ApplicationThemeManager.GetAppTheme();
            ApplyPalette(theme == ApplicationTheme.Light);
            this.ApplyHighlights(theme == ApplicationTheme.Light);

            if (!Accents.TryGetValue(this.accent, out var color))
            {
                ApplicationAccentColorManager.ApplySystemAccent();
                UseOneAccent();

                return;
            }

            ApplicationAccentColorManager.Apply(color, theme, false);
            UseOneAccent();
        }

        private static void UseOneAccent()
        {
            var resources = Application.Current.Resources;

            foreach (var key in AccentKeys)
                resources[key] = resources["AccentFillColorDefaultBrush"];
        }
    }
}