using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace VR.MassPackagePurger.UI.Helpers
{
    /// <summary>
    /// Horizontal scrolling with a tilting mouse wheel (e.g. Logitech G502): WPF has no event for WM_MOUSEHWHEEL, so the
    /// window message is caught and the scroll viewer under the mouse is moved sideways.
    /// </summary>
    public static class HorizontalWheel
    {
        private const int WmMouseHWheel = 0x020E;

        public static void Attach(Window window)
        {
            window.SourceInitialized += (_, _) =>
            {
                if (PresentationSource.FromVisual(window) is HwndSource source)
                    source.AddHook(Hook);
            };
        }

        private static IntPtr Hook(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (message != WmMouseHWheel)
                return IntPtr.Zero;

            // High word of wParam: tilt amount, positive = right (120 per notch).
            var delta = (short)((wParam.ToInt64() >> 16) & 0xFFFF);

            if (FindScrollViewer(Mouse.DirectlyOver as DependencyObject) is { } viewer)
            {
                viewer.ScrollToHorizontalOffset(viewer.HorizontalOffset + delta);
                handled = true;

                // Windows expects TRUE back so it keeps sending tilt messages while the wheel is held.
                return new IntPtr(1);
            }

            return IntPtr.Zero;
        }

        private static ScrollViewer? FindScrollViewer(DependencyObject? element)
        {
            while (element is not null)
            {
                if (element is ScrollViewer { ScrollableWidth: > 0 } viewer)
                    return viewer;

                if (element is Visual or System.Windows.Media.Media3D.Visual3D)
                    element = VisualTreeHelper.GetParent(element);
                else
                    element = LogicalTreeHelper.GetParent(element);
            }

            return null;
        }
    }
}