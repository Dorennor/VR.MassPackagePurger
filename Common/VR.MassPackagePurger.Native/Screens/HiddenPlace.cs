using System.Drawing;

namespace VR.MassPackagePurger.Native.Screens
{
    /// <summary>
    /// Where a window is out of sight although one pixel of it stays on a monitor: UI Automation does not work on windows
    /// that are fully outside.
    /// </summary>
    public static class HiddenPlace
    {
        /// <param name="screens">Every monitor, the preferred one first.</param>
        public static Point Find(Size window, IReadOnlyList<ScreenArea> screens)
        {
            // Behind the corner of one monitor can be the middle of the next one
            return screens.SelectMany(screen => GetCorners(window, screen.Bounds)).MinBy(corner => GetVisible(new(corner, window), screens));
        }

        private static IEnumerable<Point> GetCorners(Size window, Rectangle screen)
        {
            var left = screen.Left - window.Width + 1;
            var top = screen.Top - window.Height + 1;
            var right = screen.Right - 1;
            var bottom = screen.Bottom - 1;

            return [new(right, bottom), new(left, bottom), new(right, top), new(left, top)];
        }

        private static long GetVisible(Rectangle window, IReadOnlyList<ScreenArea> screens)
        {
            return screens.Select(screen => Rectangle.Intersect(window, screen.Bounds)).Sum(part => (long)part.Width * part.Height);
        }
    }
}
