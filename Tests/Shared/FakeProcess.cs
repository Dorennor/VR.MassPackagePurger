using System;
using System.Collections.Generic;
using System.Threading;

using VR.MassPackagePurger.Common.Processes;

namespace VR.MassPackagePurger.Tests.Shared
{
    /// <summary>
    /// A process that exists only in the test: it runs until <see cref="Exit"/> or <see cref="Kill"/>.
    /// </summary>
    public class FakeProcess : IRunningProcess
    {
        private static int lastId = 1_000_000;

        private volatile bool hasExited;
        private volatile bool wasKilled;

        public FakeProcess(string name = "uninstaller")
        {
            this.Id = Interlocked.Increment(ref lastId);
            this.Name = name;
        }

        public int Id { get; }

        public string Name { get; }

        public bool HasExited => this.hasExited;

        public int ExitCode { get; private set; }

        public bool HasWindow => false;

        public string FilePath { get; init; } = string.Empty;

        public string CommandLine { get; init; } = string.Empty;

        public IReadOnlyList<IRunningProcess> Children { get; init; } = [];

        /// <summary>
        /// Default: can't be measured.
        /// </summary>
        public Func<ProcessUsage?> Usage { get; init; } = () => null;

        public bool WasKilled => this.wasKilled;

        public bool HasLowPriority { get; private set; }

        public bool WasWaitedFor { get; private set; }

        public static FakeProcess Exited(int exitCode)
        {
            var process = new FakeProcess();
            process.Exit(exitCode);

            return process;
        }

        public void Exit(int exitCode)
        {
            this.ExitCode = exitCode;
            this.hasExited = true;
        }

        public IReadOnlyList<IRunningProcess> GetChildren()
        {
            return this.Children;
        }

        public ProcessUsage? GetUsage()
        {
            return this.Usage();
        }

        public void LowerPriority()
        {
            this.HasLowPriority = true;
        }

        public void Kill()
        {
            this.wasKilled = true;
            this.Exit(-1);
        }

        public void WaitForExit()
        {
            this.WasWaitedFor = true;
        }

        public bool WaitForExit(int milliseconds)
        {
            this.WasWaitedFor = true;

            return this.hasExited;
        }

        public void Dispose()
        {
            GC.SuppressFinalize(this);
        }
    }
}
