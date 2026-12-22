using System.Runtime.InteropServices;

using Windows.Win32.System.Com;
using Windows.Win32.UI.Shell;

namespace VR.MassPackagePurger.Native.Shell
{
    public static class Shortcut
    {
        private const int MaxPathLength = 260;
        private const int MaxArgumentsLength = 4096;

        /// <summary>
        /// The file or folder a .lnk file points to, empty when it can't be read or points to something without a path.
        /// </summary>
        public static unsafe string ResolveTarget(string linkPath)
        {
            return Read(linkPath, link =>
            {
                var path = stackalloc char[MaxPathLength];
                link.GetPath(path, MaxPathLength, null, 0);

                return new string(path);
            });
        }

        /// <summary>
        /// The arguments a .lnk file starts its target with, empty when it has none or can't be read.
        /// </summary>
        public static unsafe string ReadArguments(string linkPath)
        {
            return Read(linkPath, link =>
            {
                var arguments = stackalloc char[MaxArgumentsLength];
                link.GetArguments(arguments, MaxArgumentsLength);

                return new string(arguments);
            });
        }

        private static unsafe string Read(string linkPath, Func<IShellLinkW, string> read)
        {
            var link = new ShellLink();

            try
            {
                fixed (char* file = linkPath)
                    ((IPersistFile)link).Load(file, STGM.STGM_READ);

                return read((IShellLinkW)link);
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
