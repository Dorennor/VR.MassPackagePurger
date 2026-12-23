using System.Drawing;

namespace VR.MassPackagePurger.Native.Screens
{
    /// <param name="Bounds">The whole monitor, in pixels.</param>
    /// <param name="Work">Without the taskbar.</param>
    public sealed record ScreenArea(Rectangle Bounds, Rectangle Work);
}
