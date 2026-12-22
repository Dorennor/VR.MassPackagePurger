using System.Runtime.InteropServices;

namespace VR.MassPackagePurger.Helpers.Automatizer.Native
{
    internal static partial class NativeMethods
    {
        /// <summary>
        /// Width of the primary screen.
        /// </summary>
        internal const int ScreenWidth = 0;

        /// <summary>
        /// Height of the primary screen.
        /// </summary>
        internal const int ScreenHeight = 1;

        internal const uint NoSize = 0x0001;

        internal const uint NoZOrder = 0x0004;

        internal const uint NoActivate = 0x0010;

        [LibraryImport("user32.dll")]
        internal static partial int GetSystemMetrics(int index);

        [LibraryImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool SetWindowPos(IntPtr window, IntPtr insertAfter, int x, int y, int width, int height, uint flags);
    }
}
