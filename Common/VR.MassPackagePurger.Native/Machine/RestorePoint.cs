/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.ComponentModel;
using System.Management;
using System.Runtime.InteropServices;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Restore;

namespace VR.MassPackagePurger.Native.Machine
{
    /// <summary>
    /// System Restore points around an uninstall. Windows itself makes at most one point per 24 hours unless its frequency
    /// setting says otherwise.
    /// </summary>
    public static class RestorePoint
    {
        private const int MaxDescriptionLength = 255;

        /// <summary>
        /// Whether System Restore exists and is turned on.
        /// </summary>
        public static bool IsAvailable()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher(@"root\default", "SELECT * FROM SystemRestore");
                using var points = searcher.Get();

                return points.Count > 0;
            }
            catch (Exception ex) when (ex is ManagementException or COMException or UnauthorizedAccessException)
            {
                return false;
            }
        }

        /// <summary>
        /// Starts a restore point and returns its number, needed to finish it with <see cref="End"/>.
        /// </summary>
        /// <exception cref="Win32Exception">Windows refused to make the restore point.</exception>
        public static long Begin(string description)
        {
            var info = new RESTOREPOINTINFOW
            {
                dwEventType = RESTOREPOINTINFO_EVENT_TYPE.BEGIN_SYSTEM_CHANGE,
                dwRestorePtType = RESTOREPOINTINFO_TYPE.APPLICATION_UNINSTALL,
                szDescription = description[..Math.Min(description.Length, MaxDescriptionLength)],
            };

            return Send(info);
        }

        /// <exception cref="Win32Exception">Windows could not finish the restore point.</exception>
        public static void End(long sequenceNumber)
        {
            var info = new RESTOREPOINTINFOW
            {
                dwEventType = RESTOREPOINTINFO_EVENT_TYPE.END_SYSTEM_CHANGE,
                dwRestorePtType = RESTOREPOINTINFO_TYPE.APPLICATION_UNINSTALL,
                llSequenceNumber = sequenceNumber,
            };

            Send(info);
        }

        private static long Send(RESTOREPOINTINFOW info)
        {
            var succeeded = PInvoke.SRSetRestorePoint(info, out var status);

            if (!succeeded || status.nStatus != WIN32_ERROR.ERROR_SUCCESS)
                throw new Win32Exception((int)status.nStatus);

            return status.llSequenceNumber;
        }
    }
}
