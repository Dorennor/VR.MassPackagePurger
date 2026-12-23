using System.Drawing;

using FlaUI.Core.AutomationElements;

using VR.MassPackagePurger.Helpers.Automatizer.Native;
using VR.MassPackagePurger.Native.Screens;

namespace VR.MassPackagePurger.Helpers.Automatizer
{
    /// <summary>
    /// Moves an uninstaller's windows out of sight and back, to the monitor of the main program.
    /// </summary>
    internal static class UninstallerWindows
    {
        public static void Hide(Window window)
        {
            if (ScreenList.OfMainProgram() is { } main)
                Move(window, HiddenPlace.Find(window.BoundingRectangle.Size, [main, .. ScreenList.GetAll().Where(screen => screen != main)]));
        }

        public static void Center(Window window)
        {
            if (ScreenList.OfMainProgram() is not { } main)
                return;

            var size = window.BoundingRectangle;
            Move(window, new(main.Work.X + ((main.Work.Width - size.Width) / 2), main.Work.Y + ((main.Work.Height - size.Height) / 2)));
        }

        private static void Move(Window window, Point place)
        {
            var handle = window.Properties.NativeWindowHandle.ValueOrDefault;

            if (handle != IntPtr.Zero)
                NativeMethods.SetWindowPos(handle, IntPtr.Zero, place.X, place.Y, 0, 0, NativeMethods.NoSize | NativeMethods.NoZOrder | NativeMethods.NoActivate);
        }
    }
}
