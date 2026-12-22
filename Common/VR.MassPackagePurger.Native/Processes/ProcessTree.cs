using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

using Windows.Win32;
using Windows.Win32.System.Diagnostics.ToolHelp;

namespace VR.MassPackagePurger.Native.Processes
{
    public static class ProcessTree
    {
        /// <summary>
        /// Ids of the processes a process started itself (not their own children), from one snapshot of the system.
        /// Windows gives the id of an ended process to a new one, and the children of the ended one still name it as their
        /// parent. So whatever is older than <paramref name="startedAt"/> is a stranger: it must not be clicked or ended.
        /// </summary>
        public static IReadOnlyList<int> GetChildIds(int processId, DateTime startedAt)
        {
            using var snapshot = PInvoke.CreateToolhelp32Snapshot_SafeHandle(CREATE_TOOLHELP_SNAPSHOT_FLAGS.TH32CS_SNAPPROCESS, 0);

            if (snapshot.IsInvalid)
                return [];

            var children = new List<int>();
            var entry = new PROCESSENTRY32 { dwSize = (uint)Marshal.SizeOf<PROCESSENTRY32>() };

            for (var found = PInvoke.Process32First(snapshot, ref entry); found; found = PInvoke.Process32Next(snapshot, ref entry))
            {
                if (entry.th32ParentProcessID == (uint)processId && entry.th32ProcessID != (uint)processId
                    && GetStartTime((int)entry.th32ProcessID) >= startedAt)
                    children.Add((int)entry.th32ProcessID);
            }

            return children;
        }

        /// <summary>
        /// Those of <see cref="GetChildIds"/> that still run.
        /// </summary>
        public static IReadOnlyList<Process> GetChildren(int processId, DateTime startedAt)
        {
            var children = new List<Process>();

            foreach (var id in GetChildIds(processId, startedAt))
            {
                try
                {
                    children.Add(Process.GetProcessById(id));
                }
                catch (ArgumentException)
                {
                    // Ended by now.
                }
            }

            return children;
        }

        /// <summary>
        /// Null when the process is gone or may not be read.
        /// </summary>
        public static DateTime? GetStartTime(Process process)
        {
            try
            {
                return process.StartTime;
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
            {
                return null;
            }
        }

        private static DateTime? GetStartTime(int processId)
        {
            try
            {
                using var process = Process.GetProcessById(processId);

                return GetStartTime(process);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }
}
