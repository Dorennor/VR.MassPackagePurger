using System.ComponentModel;

namespace VR.MassPackagePurger.Common.Processes
{
    /// <summary>
    /// A process on the PC. As with <see cref="System.Diagnostics.Process"/>, members may throw
    /// <see cref="InvalidOperationException"/> or <see cref="Win32Exception"/> once it is gone or when access is denied.
    /// </summary>
    public interface IRunningProcess : IDisposable
    {
        int Id { get; }

        string Name { get; }

        bool HasExited { get; }

        int ExitCode { get; }

        /// <summary>
        /// It shows a main window right now.
        /// </summary>
        bool HasWindow { get; }

        /// <summary>
        /// Full path of its exe.
        /// </summary>
        string FilePath { get; }

        /// <summary>
        /// Exe path and command line (slow: a WMI query).
        /// </summary>
        string CommandLine { get; }

        /// <summary>
        /// The processes it started that still run (slow: a WMI query).
        /// </summary>
        IReadOnlyList<IRunningProcess> GetChildren();

        /// <summary>
        /// Null when the process is gone or may not be read.
        /// </summary>
        ProcessUsage? GetUsage();

        /// <summary>
        /// Lets other programs go first (priority below normal).
        /// </summary>
        void LowerPriority();

        void Kill();

        void WaitForExit();

        /// <summary>
        /// False when it still runs after the timeout.
        /// </summary>
        bool WaitForExit(int milliseconds);
    }
}
