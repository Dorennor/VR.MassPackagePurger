using System.Runtime.InteropServices;

namespace VR.MassPackagePurger.UI.Shared.Helpers.Native
{
    internal static partial class NativeMethods
    {
        internal const uint NoSize = 0x0001;

        internal const uint NoZOrder = 0x0004;

        internal const uint NoActivate = 0x0010;

        [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)]
        internal static partial int SetCurrentProcessExplicitAppUserModelID(string id);

        [LibraryImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool SetWindowPos(IntPtr window, IntPtr insertAfter, int x, int y, int width, int height, uint flags);
    }
}