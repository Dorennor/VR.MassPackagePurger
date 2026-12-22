using System.ComponentModel;
using System.Diagnostics;

using VR.MassPackagePurger.UI.Helpers.Native;

namespace VR.MassPackagePurger.UI.Apps
{
    /// <summary>
    /// BCU's window targeter: which program owns the window under the mouse.
    /// </summary>
    public static class WindowTargeting
    {
        /// <summary>
        /// The executable of the window under the cursor, or null for no window, this app itself or a process Windows
        /// does not let us read.
        /// </summary>
        public static TargetedProcess? GetProcessUnderCursor()
        {
            if (!NativeMethods.GetCursorPos(out var point))
                return null;

            var window = NativeMethods.WindowFromPoint(point);

            if (window == IntPtr.Zero)
                return null;

            var root = NativeMethods.GetAncestor(window, NativeMethods.RootAncestor);

            if (root != IntPtr.Zero)
                window = root;

            NativeMethods.GetWindowThreadProcessId(window, out var processId);

            if (processId == 0 || processId == Environment.ProcessId)
                return null;

            try
            {
                using var process = Process.GetProcessById((int)processId);

                if (process.MainModule?.FileName is not { Length: > 0 } path)
                    return null;

                return new(process.ProcessName, path);
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception or NotSupportedException)
            {
                return null;
            }
        }
    }
}