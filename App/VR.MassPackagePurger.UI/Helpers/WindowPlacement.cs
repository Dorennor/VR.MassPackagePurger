using System.Windows;

using VR.MassPackagePurger.Models.Settings;

namespace VR.MassPackagePurger.UI.Helpers
{
    /// <summary>
    /// Restores and captures the window bounds. BCU forgets "maximized" when it is closed minimized; here the state before
    /// minimizing is what gets saved.
    /// </summary>
    public static class WindowPlacement
    {
        private const double MinVisible = 120;

        public static void Apply(Window window, WindowPlacementSettings settings)
        {
            if (settings.Width is { } width && settings.Height is { } height && settings.Left is { } left && settings.Top is { } top
                && IsOnScreen(left, top, width, height))
            {
                window.WindowStartupLocation = WindowStartupLocation.Manual;
                window.Left = left;
                window.Top = top;
                window.Width = Math.Max(width, window.MinWidth);
                window.Height = Math.Max(height, window.MinHeight);
            }

            if (settings.IsMaximized)
                window.WindowState = WindowState.Maximized;
        }

        public static void Capture(Window window, WindowPlacementSettings settings, bool wasMaximizedBeforeMinimize)
        {
            var bounds = window.RestoreBounds;

            if (window.WindowState == WindowState.Normal)
                bounds = new(window.Left, window.Top, window.ActualWidth, window.ActualHeight);

            if (!bounds.IsEmpty && bounds.Width > 0 && bounds.Height > 0)
            {
                settings.Left = bounds.Left;
                settings.Top = bounds.Top;
                settings.Width = bounds.Width;
                settings.Height = bounds.Height;
            }

            if (window.WindowState == WindowState.Minimized)
                settings.IsMaximized = wasMaximizedBeforeMinimize;
            else
                settings.IsMaximized = window.WindowState == WindowState.Maximized;
        }

        /// <summary>
        /// At least a corner of the title bar must be on the virtual screen (a monitor may have been unplugged since).
        /// </summary>
        private static bool IsOnScreen(double left, double top, double width, double height)
        {
            var screenLeft = SystemParameters.VirtualScreenLeft;
            var screenTop = SystemParameters.VirtualScreenTop;
            var screenRight = screenLeft + SystemParameters.VirtualScreenWidth;
            var screenBottom = screenTop + SystemParameters.VirtualScreenHeight;

            return width > 0 && height > 0
                && left + width - MinVisible > screenLeft
                && left + MinVisible < screenRight
                && top >= screenTop - 10
                && top + MinVisible < screenBottom;
        }
    }
}