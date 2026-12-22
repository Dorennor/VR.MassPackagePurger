using System.Diagnostics;

namespace VR.MassPackagePurger.Common.Processes
{
    /// <summary>
    /// The real processes of this PC.
    /// </summary>
    public class SystemProcessRunner : IProcessRunner
    {
        public IRunningProcess? Start(ProcessStartInfo startInfo)
        {
            var process = Process.Start(startInfo);

            if (process is null)
                return null;

            return new SystemProcess(process);
        }

        public IReadOnlyList<IRunningProcess> GetProcesses()
        {
            return [.. Process.GetProcesses().Select(process => new SystemProcess(process))];
        }

        public IReadOnlyList<IRunningProcess> GetProcessesByName(string name)
        {
            return [.. Process.GetProcessesByName(name).Select(process => new SystemProcess(process))];
        }
    }
}
