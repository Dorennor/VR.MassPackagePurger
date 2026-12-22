using System.Security;

using Microsoft.Win32;

using Windows.Win32;

namespace VR.MassPackagePurger.Native.Shell
{
    /// <summary>
    /// Foresees what <see cref="FileDeletion.Recycle"/> will do, from the settings of the Recycle Bin.
    /// </summary>
    public static class RecycleBin
    {
        private const string VolumesPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\BitBucket\Volume";
        private const int MaxPathLength = 1024;
        private const int VolumeNameLength = 50;
        private const long Megabyte = 1024 * 1024;

        /// <summary>
        /// False for network and removable drives, when the Recycle Bin is off there, and for more than it may hold.
        /// </summary>
        public static bool CanHold(string path, long size)
        {
            Span<char> root = stackalloc char[MaxPathLength];

            if (path.StartsWith(@"\\", StringComparison.Ordinal) || !PInvoke.GetVolumePathName(path, root))
                return false;

            var drive = root[..root.IndexOf('\0')].ToString();

            if (new DriveInfo(drive[..1]).DriveType != DriveType.Fixed)
                return false;

            Span<char> volume = stackalloc char[VolumeNameLength];

            if (!PInvoke.GetVolumeNameForVolumeMountPoint(drive, volume))
                return true;

            return CanVolumeHold(volume[..volume.IndexOf('\0')].ToString(), size);
        }

        /// <param name="volume">"\\?\Volume{id}\".</param>
        private static bool CanVolumeHold(string volume, long size)
        {
            var id = volume[volume.IndexOf('{')..(volume.IndexOf('}') + 1)];

            try
            {
                using var key = Registry.CurrentUser.OpenSubKey($@"{VolumesPath}\{id}");

                if (key?.GetValue("NukeOnDelete") is 1)
                    return false;

                return key?.GetValue("MaxCapacity") is not int capacity || size <= (uint)capacity * Megabyte;
            }
            catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException)
            {
                return true;
            }
        }
    }
}