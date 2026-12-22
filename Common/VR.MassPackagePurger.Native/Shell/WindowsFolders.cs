using System.Runtime.InteropServices;

using Windows.Win32;
using Windows.Win32.UI.Shell;

namespace VR.MassPackagePurger.Native.Shell
{
    /// <summary>
    /// Paths of the folders Windows knows, also when they don't exist (yet).
    /// </summary>
    public static class WindowsFolders
    {
        private const int MaxPathLength = 260;

        public static string WindowsDirectory => Get(Environment.SpecialFolder.Windows);

        public static string SystemDirectory => Get(Environment.SpecialFolder.System);

        public static string ProgramFiles => Get(Environment.SpecialFolder.ProgramFiles);

        /// <summary>
        /// The same as <see cref="ProgramFiles"/> on 32-bit Windows.
        /// </summary>
        public static string ProgramFilesX86
        {
            get
            {
                var path = Get(Environment.SpecialFolder.ProgramFilesX86);

                if (path.Length > 0)
                    return path;

                return ProgramFiles;
            }
        }

        public static string UserProfile => Get(Environment.SpecialFolder.UserProfile);

        public static string AppData => Get(Environment.SpecialFolder.ApplicationData);

        public static string LocalAppData => Get(Environment.SpecialFolder.LocalApplicationData);

        public static string CommonAppData => Get(Environment.SpecialFolder.CommonApplicationData);

        public static string Programs => Get(Environment.SpecialFolder.Programs);

        public static string CommonPrograms => Get(Environment.SpecialFolder.CommonPrograms);

        public static string Startup => Get(Environment.SpecialFolder.Startup);

        public static string CommonStartup => Get(Environment.SpecialFolder.CommonStartup);

        public static string Desktop => Get(Environment.SpecialFolder.DesktopDirectory);

        public static string CommonDesktop => Get(Environment.SpecialFolder.CommonDesktopDirectory);

        public static string? Downloads => TryGet(PInvoke.FOLDERID_Downloads);

        /// <summary>
        /// Every folder that belongs to Windows or the user and must never be offered as an app's leftover.
        /// </summary>
        public static IReadOnlyList<string> GetAll()
        {
            var special = Enum.GetValues<Environment.SpecialFolder>().Select(Get);
            string[] other = [GetPrinterShortcuts(), TryGet(PInvoke.FOLDERID_CommonTemplates) ?? string.Empty];

            return [.. special.Concat(other).Where(path => path.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)];
        }

        /// <summary>
        /// The path of a KNOWNFOLDERID, or null when this Windows doesn't have it.
        /// </summary>
        public static string? TryGet(Guid folderId)
        {
            var result = PInvoke.SHGetKnownFolderPath(folderId, KNOWN_FOLDER_FLAG.KF_FLAG_DONT_VERIFY, null, out var path);

            using (path)
            {
                if (result.Failed)
                    return null;

                // The handle's own ToString is the name of its type, not the path.
                return Marshal.PtrToStringUni(path.DangerousGetHandle());
            }
        }

        /// <summary>
        /// Only the old call knows this folder; .NET and the newer one return nothing.
        /// </summary>
        private static unsafe string GetPrinterShortcuts()
        {
            var path = stackalloc char[MaxPathLength];

            if (!PInvoke.SHGetSpecialFolderPath(default, path, (int)PInvoke.CSIDL_PRINTHOOD, false))
                return string.Empty;

            return new string(path);
        }

        private static string Get(Environment.SpecialFolder folder)
        {
            return Environment.GetFolderPath(folder, Environment.SpecialFolderOption.DoNotVerify);
        }
    }
}
