using System.Management;

namespace VR.MassPackagePurger.Native.Processes
{
    public static class ProcessCommandLine
    {
        /// <summary>
        /// Null when the process is gone or may not be read (slow: a WMI query).
        /// </summary>
        public static string? Read(int processId)
        {
            using var searcher = new ManagementObjectSearcher($"SELECT CommandLine FROM Win32_Process WHERE ProcessId = {processId}");
            using var found = searcher.Get();

            foreach (var process in found.Cast<ManagementObject>())
            {
                using (process)
                    return process["CommandLine"] as string;
            }

            return null;
        }
    }
}
