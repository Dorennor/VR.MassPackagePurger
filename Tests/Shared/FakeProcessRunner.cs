using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;

using VR.MassPackagePurger.Common.Processes;

namespace VR.MassPackagePurger.Tests.Shared
{
    /// <summary>
    /// Records what would be started and answers with fake processes; nothing runs. By default each start is a process
    /// that already ended with exit code 0.
    /// </summary>
    public class FakeProcessRunner : IProcessRunner
    {
        private readonly Lock gate = new();
        private readonly List<ProcessStartInfo> started = [];
        private readonly List<IRunningProcess> running = [];

        public Func<ProcessStartInfo, IRunningProcess?> OnStart { get; set; } = _ => FakeProcess.Exited(0);

        public IReadOnlyList<ProcessStartInfo> Started
        {
            get
            {
                lock (this.gate)
                    return [.. this.started];
            }
        }

        /// <summary>
        /// "file|arguments" of every start, in order.
        /// </summary>
        public IReadOnlyList<string> Commands => [.. this.Started.Select(start => start.FileName + "|" + start.Arguments.Trim())];

        /// <summary>
        /// A process of the PC, listed by <see cref="GetProcesses"/> until it ends.
        /// </summary>
        public void AddRunning(IRunningProcess process)
        {
            lock (this.gate)
                this.running.Add(process);
        }

        public IRunningProcess? Start(ProcessStartInfo startInfo)
        {
            lock (this.gate)
                this.started.Add(startInfo);

            return this.OnStart(startInfo);
        }

        public IReadOnlyList<IRunningProcess> GetProcesses()
        {
            lock (this.gate)
                return [.. this.running.Where(process => !process.HasExited)];
        }

        public IReadOnlyList<IRunningProcess> GetProcessesByName(string name)
        {
            return [.. this.GetProcesses().Where(process => process.Name.Equals(name, StringComparison.OrdinalIgnoreCase))];
        }
    }
}
