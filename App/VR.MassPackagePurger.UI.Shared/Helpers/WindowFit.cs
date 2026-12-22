using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

using VR.MassPackagePurger.UI.Shared.Helpers.Native;

namespace VR.MassPackagePurger.UI.Shared.Helpers
{
    /// <summary>
    /// Keeps every window usable on small screens and at high scaling: when a window opens it is shrunk to the work area
    /// of its own monitor (taskbar excluded), its minimum size too, and moved fully on screen. Sizes in XAML stay the
    /// preferred size on big screens.
    /// </summary>
    public static class WindowFit
    {
        /// <summary>
        /// Room left around a fitted window, in device-independent pixels.
        /// </summary>
        private const double Gap = 12;

        /// <summary>
        /// Opens the window at the right edge of its monitor, so windows in the middle of the screen stay visible.
        /// </summary>
        public static readonly DependencyProperty IsAtRightEdgeProperty = DependencyProperty.RegisterAttached(
            "IsAtRightEdge", typeof(bool), typeof(WindowFit), new PropertyMetadata(false));

        public static bool GetIsAtRightEdge(Window window)
        {
            return (bool)window.GetValue(IsAtRightEdgeProperty);
        }

        public static void SetIsAtRightEdge(Window window, bool value)
        {
            window.SetValue(IsAtRightEdgeProperty, value);
        }

        public static void Register()
        {
            EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler(OnWindowLoaded));
        }

        private static void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            if (sender is Window window && ReferenceEquals(e.OriginalSource, window))
                Fit(window);
        }

        private static void Fit(Window window)
        {
            if (GetWorkArea(window) is not { } work)
                return;

            var maxWidth = Math.Max(200, work.Width - (2 * Gap));
            var maxHeight = Math.Max(200, work.Height - (2 * Gap));
            window.MinWidth = Math.Min(window.MinWidth, maxWidth);
            window.MinHeight = Math.Min(window.MinHeight, maxHeight);

            // Content-sized dialogs grow with their content; a cap keeps their buttons on screen.
            if (window.SizeToContent != SizeToContent.Manual)
                window.MaxHeight = Math.Min(window.MaxHeight, maxHeight);

            if (window.WindowState == WindowState.Minimized)
                window.StateChanged += OnFirstRestored;

            if (window.WindowState != WindowState.Normal)
                return;

            var oldWidth = window.ActualWidth;
            var oldHeight = window.ActualHeight;

            if (window.ActualWidth > maxWidth)
                window.Width = maxWidth;

            if (window.ActualHeight > maxHeight && window.SizeToContent == SizeToContent.Manual)
                window.Height = maxHeight;

            var width = Math.Min(window.ActualWidth, maxWidth);
            var height = Math.Min(window.ActualHeight, maxHeight);

            // A shrunk dialog stays centred where it was meant to be.
            if (width < oldWidth)
                window.Left += (oldWidth - width) / 2;

            if (height < oldHeight)
                window.Top += (oldHeight - height) / 2;

            if (GetIsAtRightEdge(window))
                window.Left = work.Right;

            window.Left = Math.Clamp(window.Left, work.Left + Gap, Math.Max(work.Left + Gap, work.Right - width - Gap));
            window.Top = Math.Clamp(window.Top, work.Top + Gap, Math.Max(work.Top + Gap, work.Bottom - height - Gap));
        }

        /// <summary>
        /// A window that starts minimized gets its place when it is opened.
        /// </summary>
        private static void OnFirstRestored(object? sender, EventArgs e)
        {
            if (sender is not Window window || window.WindowState == WindowState.Minimized)
                return;

            window.StateChanged -= OnFirstRestored;
            Fit(window);
        }

        /// <summary>
        /// Work area of the window's monitor in device-independent pixels.
        /// </summary>
        private static Rect? GetWorkArea(Window window)
        {
            var handle = new WindowInteropHelper(window).Handle;

            if (handle == IntPtr.Zero)
                return null;

            var monitor = NativeMethods.MonitorFromWindow(handle, NativeMethods.MonitorDefaultToNearest);
            var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };

            if (monitor == IntPtr.Zero || !NativeMethods.GetMonitorInfo(monitor, ref info))
                return null;

            var dpi = VisualTreeHelper.GetDpi(window);
            var work = info.Work;

            return new Rect(work.Left / dpi.DpiScaleX, work.Top / dpi.DpiScaleY,
                (work.Right - work.Left) / dpi.DpiScaleX, (work.Bottom - work.Top) / dpi.DpiScaleY);
        }
    }
}