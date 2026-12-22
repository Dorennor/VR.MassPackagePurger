using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

using VR.MassPackagePurger.ViewModels.Main;

namespace VR.MassPackagePurger.UI.Helpers
{
    /// <summary>
    /// Fast scrolling with a free-spinning wheel (e.g. Logitech G502 X). WPF moves a list by the same step for every wheel
    /// message, however many notches are in it.
    /// </summary>
    public sealed class FastWheel
    {
        /// <summary>
        /// What WPF scrolls per line, so a single notch moves the list as before.
        /// </summary>
        private const double LineHeight = 16;

        private readonly WheelSpeed speed = new();
        private double? target;

        private FastWheel()
        {
        }

        public static void Attach(Control list)
        {
            var wheel = new FastWheel();
            list.PreviewMouseWheel += wheel.OnWheel;
            list.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((_, _) => wheel.target = null));
        }

        private void OnWheel(object sender, MouseWheelEventArgs e)
        {
            // Touchpads send parts of a notch, and "one screen at a time" has no lines: both stay with WPF
            if (Math.Abs(e.Delta) < WheelSpeed.Notch || SystemParameters.WheelScrollLines <= 0)
                return;

            // The filter popups of the columns are not above the list in the visual tree and scroll by themselves
            if (FindScrollViewer(e.OriginalSource as DependencyObject) is not { } viewer || !((Visual)sender).IsAncestorOf(viewer))
                return;

            // The viewer moves only with the next frame, so turns before it add up here
            var from = this.target ?? viewer.VerticalOffset;
            var distance = this.speed.GetNotches(e.Delta, e.Timestamp) * SystemParameters.WheelScrollLines;

            // Some lists count their offset in rows
            if (viewer.CanContentScroll && VirtualizingPanel.GetScrollUnit((DependencyObject)sender) == ScrollUnit.Item)
                distance = Math.Round(distance);
            else
                distance *= LineHeight;

            var to = Math.Clamp(from + distance, 0, viewer.ScrollableHeight);
            e.Handled = true;

            if (to == viewer.VerticalOffset)
            {
                this.target = null;

                return;
            }

            this.target = to;
            viewer.ScrollToVerticalOffset(to);
        }

        private static ScrollViewer? FindScrollViewer(DependencyObject? element)
        {
            while (element is Visual)
            {
                if (element is ScrollViewer viewer)
                    return viewer;

                element = VisualTreeHelper.GetParent(element);
            }

            return null;
        }
    }
}
