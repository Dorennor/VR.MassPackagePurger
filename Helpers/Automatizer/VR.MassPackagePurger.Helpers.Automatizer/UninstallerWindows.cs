using FlaUI.Core.AutomationElements;

using VR.MassPackagePurger.Helpers.Automatizer.Native;

namespace VR.MassPackagePurger.Helpers.Automatizer
{
    /// <summary>
    /// Moves an uninstaller's windows out of sight and back.
    /// </summary>
    internal static class UninstallerWindows
    {
        /// <summary>
        /// One pixel stays on screen: UI Automation does not work on windows that are fully outside.
        /// </summary>
        public static void Hide(Window window)
        {
            Move(window, NativeMethods.GetSystemMetrics(NativeMethods.ScreenWidth) - 1, NativeMethods.GetSystemMetrics(NativeMethods.ScreenHeight) - 1);
        }

        public static void Center(Window window)
        {
            var size = window.BoundingRectangle;
            var x = (NativeMethods.GetSystemMetrics(NativeMethods.ScreenWidth) - size.Width) / 2;
            var y = (NativeMethods.GetSystemMetrics(NativeMethods.ScreenHeight) - size.Height) / 2;
            Move(window, x, y);
        }

        private static void Move(Window window, int x, int y)
        {
            var handle = window.Properties.NativeWindowHandle.ValueOrDefault;

            if (handle != IntPtr.Zero)
                NativeMethods.SetWindowPos(handle, IntPtr.Zero, x, y, 0, 0, NativeMethods.NoSize | NativeMethods.NoZOrder | NativeMethods.NoActivate);
        }
    }
}
