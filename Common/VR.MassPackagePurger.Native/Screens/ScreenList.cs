using System.Drawing;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Gdi;

namespace VR.MassPackagePurger.Native.Screens
{
    public static class ScreenList
    {
        /// <summary>
        /// The monitor of a window: the one with most of it, for a minimized window the one it returns to.
        /// </summary>
        public static ScreenArea? Of(IntPtr window)
        {
            return Read(PInvoke.MonitorFromWindow(new(window), MONITOR_FROM_FLAGS.MONITOR_DEFAULTTONEAREST));
        }

        /// <summary>
        /// The monitor of the main program's window, or the primary one while it is not open.
        /// </summary>
        public static ScreenArea? OfMainProgram()
        {
            return Read(PInvoke.MonitorFromWindow(new(MainProgramWindow.Find()), MONITOR_FROM_FLAGS.MONITOR_DEFAULTTOPRIMARY));
        }

        public static unsafe IReadOnlyList<ScreenArea> GetAll()
        {
            var screens = new List<ScreenArea>();

            PInvoke.EnumDisplayMonitors(default, null, (monitor, _, _, _) =>
            {
                if (Read(monitor) is { } screen)
                    screens.Add(screen);

                return true;
            }, 0);

            return screens;
        }

        private static ScreenArea? Read(HMONITOR monitor)
        {
            var info = new MONITORINFO { cbSize = (uint)System.Runtime.InteropServices.Marshal.SizeOf<MONITORINFO>() };

            if (!PInvoke.GetMonitorInfo(monitor, ref info))
                return null;

            return new(ToRectangle(info.rcMonitor), ToRectangle(info.rcWork));
        }

        private static Rectangle ToRectangle(RECT area)
        {
            return Rectangle.FromLTRB(area.left, area.top, area.right, area.bottom);
        }
    }
}
