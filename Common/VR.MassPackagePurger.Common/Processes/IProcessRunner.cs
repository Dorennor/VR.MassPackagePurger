using System.Diagnostics;

namespace VR.MassPackagePurger.Common.Processes
{
    /// <summary>
    /// Starts and lists processes. Everything that runs an uninstaller or another command goes through it, so tests can
    /// check what would run without running it.
    /// </summary>
    public interface IProcessRunner
    {
        /// <summary>
        /// Null when no new process came out of it (the shell reused a running one).
        /// </summary>
        IRunningProcess? Start(ProcessStartInfo startInfo);

        IReadOnlyList<IRunningProcess> GetProcesses();

        /// <summary>
        /// By name without ".exe".
        /// </summary>
        IReadOnlyList<IRunningProcess> GetProcessesByName(string name);
    }
}
