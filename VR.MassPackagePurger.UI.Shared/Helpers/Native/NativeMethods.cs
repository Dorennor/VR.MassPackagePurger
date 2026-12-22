using System.Runtime.InteropServices;

namespace VR.MassPackagePurger.UI.Shared.Helpers.Native
{
    internal static partial class NativeMethods
    {
        internal const uint MonitorDefaultToNearest = 2;

        [LibraryImport("user32.dll")]
        internal static partial IntPtr MonitorFromWindow(IntPtr window, uint flags);

        [LibraryImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
    }
}
