using System.Runtime.InteropServices;

namespace VR.MassPackagePurger.UI.Helpers.Native
{
    internal static partial class NativeMethods
    {
        [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool ShutdownBlockReasonCreate(IntPtr window, string reason);

        [LibraryImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool ShutdownBlockReasonDestroy(IntPtr window);

        internal const uint RootAncestor = 2;

        [LibraryImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool GetCursorPos(out NativePoint point);

        [LibraryImport("user32.dll")]
        internal static partial IntPtr WindowFromPoint(NativePoint point);

        [LibraryImport("user32.dll")]
        internal static partial IntPtr GetAncestor(IntPtr window, uint flags);

        [LibraryImport("user32.dll")]
        internal static partial uint GetWindowThreadProcessId(IntPtr window, out uint processId);
    }
}