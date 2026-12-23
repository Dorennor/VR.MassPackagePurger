using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

using VR.MassPackagePurger.Native.Screens;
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

        private static bool followsMainProgram;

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

        /// <summary>
        /// For the helper programs: their windows open on the monitor of the main program, wherever the mouse is.
        /// </summary>
        public static void FollowMainProgram()
        {
            followsMainProgram = true;
        }

        private static void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            if (sender is Window window && ReferenceEquals(e.OriginalSource, window))
                Fit(window);
        }

        private static void Fit(Window window)
        {
            var isCentered = followsMainProgram && window.Owner is null && window.WindowState == WindowState.Normal;

            if (isCentered)
                MoveToMainProgram(window);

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
            var left = window.Left + (Math.Max(0, oldWidth - width) / 2);
            var top = window.Top + (Math.Max(0, oldHeight - height) / 2);

            if (isCentered)
            {
                left = work.Left + ((work.Width - width) / 2);
                top = work.Top + ((work.Height - height) / 2);
            }

            if (GetIsAtRightEdge(window))
                left = work.Right;

            // Set once: on its way over the edge the window would get the scaling of the next monitor and stay there
            window.Left = Math.Clamp(left, work.Left + Gap, Math.Max(work.Left + Gap, work.Right - width - Gap));
            window.Top = Math.Clamp(top, work.Top + Gap, Math.Max(work.Top + Gap, work.Bottom - height - Gap));
        }

        /// <summary>
        /// A window that starts minimized gets its place when it is opened.
        /// </summary>
        private static void OnFirstRestored(object? sender, EventArgs e)
        {
            if (sender is not Window window || window.WindowState == WindowState.Minimized)
                return;

            window.StateChanged -= OnFirstRestored;

            // Windows is still restoring it and would put it back
            window.Dispatcher.BeginInvoke(() => Fit(window));
        }

        /// <summary>
        /// In pixels, because the scaling of the other monitor counts only once the window is there.
        /// </summary>
        private static void MoveToMainProgram(Window window)
        {
            var handle = new WindowInteropHelper(window).Handle;

            if (handle == IntPtr.Zero || ScreenList.OfMainProgram() is not { } main || main == ScreenList.Of(handle))
                return;

            NativeMethods.SetWindowPos(handle, IntPtr.Zero, main.Work.X + (main.Work.Width / 4), main.Work.Y + (main.Work.Height / 4), 0, 0,
                NativeMethods.NoSize | NativeMethods.NoZOrder | NativeMethods.NoActivate);
        }

        /// <summary>
        /// Work area of the window's monitor in device-independent pixels.
        /// </summary>
        private static Rect? GetWorkArea(Window window)
        {
            var handle = new WindowInteropHelper(window).Handle;

            if (handle == IntPtr.Zero || ScreenList.Of(handle) is not { } screen)
                return null;

            var dpi = VisualTreeHelper.GetDpi(window);
            var work = screen.Work;

            return new Rect(work.Left / dpi.DpiScaleX, work.Top / dpi.DpiScaleY,
                (work.Right - work.Left) / dpi.DpiScaleX, (work.Bottom - work.Top) / dpi.DpiScaleY);
        }
    }
}