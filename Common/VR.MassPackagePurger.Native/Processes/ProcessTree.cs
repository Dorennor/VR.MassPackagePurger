using System.Runtime.InteropServices;

using Windows.Win32;
using Windows.Win32.System.Diagnostics.ToolHelp;

namespace VR.MassPackagePurger.Native.Processes
{
    public static class ProcessTree
    {
        /// <summary>
        /// Ids of the processes a process started itself (not their own children), from one snapshot of the system.
        /// </summary>
        public static IReadOnlyList<int> GetChildIds(int processId)
        {
            using var snapshot = PInvoke.CreateToolhelp32Snapshot_SafeHandle(CREATE_TOOLHELP_SNAPSHOT_FLAGS.TH32CS_SNAPPROCESS, 0);

            if (snapshot.IsInvalid)
                return [];

            var children = new List<int>();
            var entry = new PROCESSENTRY32 { dwSize = (uint)Marshal.SizeOf<PROCESSENTRY32>() };

            for (var found = PInvoke.Process32First(snapshot, ref entry); found; found = PInvoke.Process32Next(snapshot, ref entry))
            {
                if (entry.th32ParentProcessID == (uint)processId && entry.th32ProcessID != (uint)processId)
                    children.Add((int)entry.th32ProcessID);
            }

            return children;
        }
    }
}
