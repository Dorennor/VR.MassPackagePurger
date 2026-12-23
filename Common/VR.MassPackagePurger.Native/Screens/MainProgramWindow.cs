using System.Diagnostics;

namespace VR.MassPackagePurger.Native.Screens
{
    /// <summary>
    /// The window of the main program, as our helper programs see it.
    /// </summary>
    internal static class MainProgramWindow
    {
        private const string ProcessName = "MassPackagePurger";

        /// <returns>Zero while it is not open.</returns>
        public static IntPtr Find()
        {
            var found = IntPtr.Zero;

            foreach (var process in Process.GetProcessesByName(ProcessName))
            {
                using (process)
                {
                    if (found == IntPtr.Zero)
                        found = process.MainWindowHandle;
                }
            }

            return found;
        }
    }
}
