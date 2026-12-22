using System.ComponentModel;
using System.Diagnostics;

using Klocman.Extensions;

using VR.MassPackagePurger.Native.Processes;

namespace VR.MassPackagePurger.Common.Processes
{
    /// <summary>
    /// <see cref="Process"/> behind <see cref="IRunningProcess"/>; children and command line come from BCU's WMI helpers.
    /// </summary>
    public class SystemProcess : IRunningProcess
    {
        private readonly Process process;

        // Read at once: it can't be read any more after the process ended, and its children may still run then.
        private readonly DateTime? startedAt;
        private bool isDisposed;

        public SystemProcess(Process process)
        {
            this.process = process;
            this.startedAt = ProcessTree.GetStartTime(process);
        }

        public int Id => this.process.Id;

        public string Name => this.process.ProcessName;

        public bool HasExited => this.process.HasExited;

        public int ExitCode => this.process.ExitCode;

        public bool HasWindow
        {
            get
            {
                // The window handle is cached until a refresh.
                this.process.Refresh();

                return this.process.MainWindowHandle != IntPtr.Zero;
            }
        }

        public string FilePath => this.process.MainModule?.FileName ?? throw new Win32Exception("The process has no readable main module.");

        public string CommandLine => this.process.GetCommandLine();

        public IReadOnlyList<IRunningProcess> GetChildren()
        {
            if (this.startedAt is not { } start)
                return [];

            return [.. this.process.GetChildProcesses(start).Select(child => new SystemProcess(child))];
        }

        public ProcessUsage? GetUsage()
        {
            try
            {
                this.process.Refresh();

                return new(this.process.TotalProcessorTime, ProcessTraffic.GetBytes(this.process));
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
            {
                return null;
            }
        }

        public void LowerPriority()
        {
            this.process.PriorityClass = ProcessPriorityClass.BelowNormal;
        }

        public void Kill()
        {
            this.process.Kill();
        }

        public void WaitForExit()
        {
            this.process.WaitForExit();
        }

        public bool WaitForExit(int milliseconds)
        {
            return this.process.WaitForExit(milliseconds);
        }

        public void Dispose()
        {
            this.Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (this.isDisposed)
                return;

            if (disposing)
                this.process.Dispose();

            this.isDisposed = true;
        }
    }
}
