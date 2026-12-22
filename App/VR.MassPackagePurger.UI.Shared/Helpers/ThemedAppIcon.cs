using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

using Microsoft.Win32;

using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace VR.MassPackagePurger.UI.Shared.Helpers
{
    /// <summary>
    /// The app icon in a light and a dark variant (tools/IconGen/Svg): the title bar one follows the app theme, the
    /// taskbar one (<see cref="Window.Icon"/>) follows the Windows taskbar, which has its own light / dark setting. Both
    /// switch live. The exe file keeps the default icon.
    /// </summary>
    public static class ThemedAppIcon
    {
        private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

        private static readonly ImageSource LightIco = Load("AppIcon.Light.ico");
        private static readonly ImageSource DarkIco = Load("AppIcon.Dark.ico");
        private static readonly ImageSource LightPng = Load("AppIcon.Light.png");
        private static readonly ImageSource DarkPng = Load("AppIcon.Dark.png");

        public static void Attach(Window window, ImageIcon titleBarIcon)
        {
            void OnThemeChanged(ApplicationTheme theme, Color accent)
            {
                UpdateTitleBar(titleBarIcon);
            }

            void OnPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
            {
                window.Dispatcher.BeginInvoke(() => UpdateTaskbar(window));
            }

            ApplicationThemeManager.Changed += OnThemeChanged;
            SystemEvents.UserPreferenceChanged += OnPreferenceChanged;

            window.Loaded += (_, _) => UpdateTitleBar(titleBarIcon);
            window.Closed += (_, _) =>
            {
                ApplicationThemeManager.Changed -= OnThemeChanged;
                SystemEvents.UserPreferenceChanged -= OnPreferenceChanged;
            };

            UpdateTaskbar(window);
            UpdateTitleBar(titleBarIcon);
        }

        private static void UpdateTitleBar(ImageIcon icon)
        {
            var source = DarkPng;

            if (ApplicationThemeManager.GetAppTheme() == ApplicationTheme.Light)
                source = LightPng;

            if (!ReferenceEquals(icon.Source, source))
                icon.Source = source;
        }

        private static void UpdateTaskbar(Window window)
        {
            var source = DarkIco;

            if (IsTaskbarLight())
                source = LightIco;

            if (!ReferenceEquals(window.Icon, source))
                window.Icon = source;
        }

        /// <summary>
        /// Windows mode (taskbar, Start), not the app mode: "SystemUsesLightTheme"; missing means dark.
        /// </summary>
        private static bool IsTaskbarLight()
        {
            using var key = Registry.CurrentUser.OpenSubKey(PersonalizeKey);

            return key?.GetValue("SystemUsesLightTheme") is int value && value != 0;
        }

        private static ImageSource Load(string fileName)
        {
            var image = BitmapFrame.Create(new Uri("pack://application:,,,/VR.MassPackagePurger.UI.Shared;component/Assets/" + fileName));
            image.Freeze();

            return image;
        }
    }
}
