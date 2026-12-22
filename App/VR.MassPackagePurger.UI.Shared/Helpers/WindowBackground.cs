using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

using Wpf.Ui.Appearance;

namespace VR.MassPackagePurger.UI.Shared.Helpers
{
    /// <summary>
    /// WPF-UI paints every window it loads (and on theme changes) with its own grey background; the app's windows use
    /// <c>AppBackgroundBrush</c> instead, so dialogs match the main window.
    /// </summary>
    public static class WindowBackground
    {
        private const string BrushKey = "AppBackgroundBrush";

        public static void Register()
        {
            EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler(OnWindowLoaded));
            ApplicationThemeManager.Changed += OnThemeChanged;
        }

        private static void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            if (sender is Window window)
                Restore(window);
        }

        private static void OnThemeChanged(ApplicationTheme currentApplicationTheme, Color systemAccent)
        {
            foreach (var window in Application.Current.Windows.OfType<Window>())
                Restore(window);
        }

        /// <summary>
        /// After WPF-UI is done with its own repaint.
        /// </summary>
        private static void Restore(Window window)
        {
            window.Dispatcher.BeginInvoke(() => window.SetResourceReference(Control.BackgroundProperty, BrushKey));
        }
    }
}