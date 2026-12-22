using System.ComponentModel;
using System.Diagnostics;

using Windows.Win32;

namespace VR.MassPackagePurger.Native.Processes
{
    public static class ProcessTraffic
    {
        /// <summary>
        /// Bytes the process has read and written since it started.
        /// </summary>
        /// <exception cref="Win32Exception">The process may not be read.</exception>
        /// <exception cref="InvalidOperationException">The process has ended.</exception>
        public static long GetBytes(Process process)
        {
            if (!PInvoke.GetProcessIoCounters(process.SafeHandle, out var counters))
                throw new Win32Exception();

            return (long)(counters.ReadTransferCount + counters.WriteTransferCount);
        }
    }
}
