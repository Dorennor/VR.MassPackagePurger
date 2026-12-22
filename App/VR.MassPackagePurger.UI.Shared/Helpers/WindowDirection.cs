using System.Globalization;
using System.Windows;

namespace VR.MassPackagePurger.UI.Shared.Helpers
{
    /// <summary>
    /// Windows of a language written from right to left (Arabic) are mirrored.
    /// </summary>
    public static class WindowDirection
    {
        public static void Register()
        {
            EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler(OnLoaded));
        }

        private static void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft)
                ((Window)sender).FlowDirection = FlowDirection.RightToLeft;
        }
    }
}
