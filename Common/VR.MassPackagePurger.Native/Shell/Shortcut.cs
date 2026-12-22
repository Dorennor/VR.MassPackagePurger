using System.Runtime.InteropServices;

using Windows.Win32.System.Com;
using Windows.Win32.UI.Shell;

namespace VR.MassPackagePurger.Native.Shell
{
    public static class Shortcut
    {
        private const int MaxPathLength = 260;

        /// <summary>
        /// The file or folder a .lnk file points to, empty when it can't be read or points to something without a path.
        /// </summary>
        public static unsafe string ResolveTarget(string linkPath)
        {
            var link = new ShellLink();

            try
            {
                fixed (char* file = linkPath)
                    ((IPersistFile)link).Load(file, STGM.STGM_READ);

                var path = stackalloc char[MaxPathLength];
                ((IShellLinkW)link).GetPath(path, MaxPathLength, null, 0);

                return new string(path);
            }
            catch (Exception ex) when (ex is COMException or IOException or UnauthorizedAccessException)
            {
                return string.Empty;
            }
            finally
            {
                Marshal.FinalReleaseComObject(link);
            }
        }
    }
}
