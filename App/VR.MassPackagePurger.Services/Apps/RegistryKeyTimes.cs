using System.Runtime.InteropServices;

using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace VR.MassPackagePurger.Services.Apps
{
    /// <summary>
    /// Last write time of a registry key (RegQueryInfoKey); .NET does not expose it.
    /// </summary>
    public static partial class RegistryKeyTimes
    {
        public static DateTime? GetLastWriteTime(RegistryKey key)
        {
            var result = RegQueryInfoKey(key.Handle, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero,
                IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, out var fileTime);

            if (result != 0)
                return null;

            return DateTime.FromFileTime(fileTime);
        }

        [LibraryImport("advapi32.dll", EntryPoint = "RegQueryInfoKeyW")]
        private static partial int RegQueryInfoKey(SafeRegistryHandle key, IntPtr className, IntPtr classLength, IntPtr reserved,
            IntPtr subKeys, IntPtr maxSubKeyLength, IntPtr maxClassLength, IntPtr values, IntPtr maxValueNameLength,
            IntPtr maxValueLength, IntPtr securityDescriptor, out long lastWriteTime);
    }
}